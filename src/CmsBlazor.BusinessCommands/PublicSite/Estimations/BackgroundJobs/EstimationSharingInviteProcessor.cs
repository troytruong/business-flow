using CmsBlazor.BusinessCommands.PublicSite.Estimations.Options;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Templates;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;
using CmsBlazor.Integration.Smtp.Interfaces;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;

// Enqueued by InviteSharedConsumerCommandHandler via
// IBackgroundJobClient.Enqueue<EstimationSharingInviteProcessor>(p => p.ProcessAsync(estimationId, sharedConsumerId)),
// after InvitedDate is committed -- moves the actual SMTP call off the request thread, same
// reasoning as ExportEstimationCommandHandler moving PDF rendering off it via
// EstimationExportProcessor. No CancellationToken parameter -- Hangfire has no native support for a
// plain System.Threading.CancellationToken in a job method signature.
//
// Re-reads the row by id rather than taking ownerFullName/consumerEmail/InviteToken as job
// arguments -- the same freshness reasoning as every other processor here: if the owner removed
// the sharing (or it resolved) between enqueue and dequeue, this reflects that instead of
// mailing stale data. Unlike EstimationExportProcessor, a send failure is deliberately left to
// THROW rather than being caught and recorded on an entity -- there's no "Failed" state for an
// invite to land in, so Hangfire's own automatic-retry filter (the codebase's default; see
// Program.cs's AddHangfire -- no [AutomaticRetry] override here) is what gives a transient SMTP
// failure another attempt, the same value a background job adds over the one-shot inline send this
// replaced. Only the genuine "nothing to send" cases below are caught and logged instead.
//
// [Queue] keeps this on PublicSite.WebApi's Hangfire server alongside EstimationExportProcessor
// (see that processor's own comment for why the queue split with BackOffice.WebApi's server
// matters) under its own queue name, not "estimation-export" -- the two job types are unrelated
// and a shared queue name would misdescribe both to a future reader.
//
// Pushes a real-time "Sent" confirmation to the estimation's OWNER once the email actually goes
// out (IEstimationSharingInviteNotifier) -- InvitedDate is already stamped and visible to the
// owner synchronously, from InviteSharedConsumerCommandHandler's own HTTP response, well before
// this job even runs; this push is what tells them the async send genuinely completed rather than
// still being in flight (or silently retrying).
[Queue("estimation-invite")]
public sealed class EstimationSharingInviteProcessor
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly EstimationSharingOptions _options;
    private readonly IEmailSender _emailSender;
    private readonly IEstimationSharingInviteNotifier _notifier;
    private readonly ILogger<EstimationSharingInviteProcessor> _logger;

    public EstimationSharingInviteProcessor(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        EstimationSharingOptions options,
        IEmailSender emailSender,
        IEstimationSharingInviteNotifier notifier,
        ILogger<EstimationSharingInviteProcessor> logger)
    {
        _unitOfWork = unitOfWork;
        _options = options;
        _emailSender = emailSender;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid estimationId, Guid sharedConsumerId)
    {
        var estimation = await _unitOfWork.EstimationRepository.Query
            .AsNoTracking()
            .Include(e => e.SharedConsumers)
            .FirstOrDefaultAsync(e => e.Id == estimationId);

        var sharedConsumer = estimation?.SharedConsumers.FirstOrDefault(a => a.Id == sharedConsumerId);
        if (estimation == null || sharedConsumer == null)
        {
            _logger.LogWarning(
                "EstimationSharedConsumer {SharedConsumerId} for estimation {EstimationId} not found; invite email not sent.",
                sharedConsumerId, estimationId);
            return;
        }

        // Resolved (the target registered) or removed between enqueue and dequeue -- nothing left
        // to invite. Not an error: InviteSharedConsumerCommandHandler already rejects a call
        // against an already-resolved row, so this is only reachable via the race itself.
        if (sharedConsumer.ConsumerId != null)
        {
            _logger.LogInformation(
                "EstimationSharedConsumer {SharedConsumerId} resolved before its invite job ran; skipping.",
                sharedConsumerId);
            return;
        }

        if (string.IsNullOrEmpty(sharedConsumer.InviteToken))
        {
            _logger.LogError(
                "EstimationSharedConsumer {SharedConsumerId} has no InviteToken; invite email not sent.",
                sharedConsumerId);
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.PublicSiteWebUiBaseUrl))
        {
            _logger.LogWarning(
                "EstimationSharing:PublicSiteWebUiBaseUrl is not configured -- no invite email sent to {ConsumerEmail}.",
                sharedConsumer.ConsumerEmail);
            return;
        }

        var baseUrl = _options.PublicSiteWebUiBaseUrl.TrimEnd('/');
        var registerUrl = $"{baseUrl}/register?email={Uri.EscapeDataString(sharedConsumer.ConsumerEmail)}";
        var declineUrl = $"{baseUrl}/estimate-invite/decline?token={Uri.EscapeDataString(sharedConsumer.InviteToken)}";
        var html = EstimationSharingEmailTemplateRenderer.RenderInviteEmail(
            estimation.OwnerFullName, sharedConsumer.ConsumerEmail, registerUrl, declineUrl);

        await _emailSender.SendAsync(sharedConsumer.ConsumerEmail, "You've been invited to view an NDIS estimate", html);

        // Wrapped separately from the send above and deliberately non-fatal: a push failure here
        // must not make this job throw, since Hangfire's automatic-retry filter would then retry a
        // job whose email already went out, resending a real invite to someone who already has one.
        try
        {
            await _notifier.NotifyInviteSentAsync(estimation.OwnerId, new EstimationSharingInviteSentMessage
            {
                EstimationId = estimation.Id,
                SharedConsumerId = sharedConsumer.Id,
                ConsumerEmail = sharedConsumer.ConsumerEmail,
                Status = "Sent",
                SentAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invite email to {ConsumerEmail} sent successfully, but the real-time notification failed.", sharedConsumer.ConsumerEmail);
        }
    }
}
