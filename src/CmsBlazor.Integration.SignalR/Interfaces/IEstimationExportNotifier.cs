using CmsBlazor.Integration.SignalR.Models;

namespace CmsBlazor.Integration.SignalR.Interfaces;

// Lets EstimationExportProcessor (a Hangfire job, in BusinessCommands) push a real-time update to
// whichever consumer owns the export, without BusinessCommands taking a dependency on
// PublicSite.WebApi (where the Hub actually lives) -- same "define the interface where it's
// consumed, implement it where the concrete pieces live" shape as IHtmlToPdfRenderer/IEmailSender.
public interface IEstimationExportNotifier
{
    Task NotifyExportStatusChangedAsync(Guid consumerId, EstimationExportStatusChangedMessage message, CancellationToken cancellationToken = default);
}
