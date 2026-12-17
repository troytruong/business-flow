using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Templates;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Integration.Smtp.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.CommandHandlers;

public class ResetConsumerPasswordCommandHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<ResetConsumerPasswordCommand, ConsumerResponse>
{
    private const int TemporaryPasswordValidityDays = 3;

    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IPasswordHasher<ConsumerIdentityEntity> _passwordHasher;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<ResetConsumerPasswordCommandHandler> _logger;

    public ResetConsumerPasswordCommandHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IPasswordHasher<ConsumerIdentityEntity> passwordHasher,
        IEmailSender emailSender,
        ILogger<ResetConsumerPasswordCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(ResetConsumerPasswordCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var consumer = await _unitOfWork.ConsumerRepository.Query
            .Include(u => u.Roles)
            .FirstAsync(u => u.Id == command.Id && !u.IsDeleted, cancellationToken);

        ConsumerResponse response;
        try
        {
            response = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                consumer.PasswordHash = _passwordHasher.HashPassword(consumer, command.Request.NewPassword);
                // Rotates the security stamp -- same as UserManager.ResetPasswordAsync would do,
                // invalidating anything (e.g. a still-outstanding self-service reset link) tied to
                // the previous stamp.
                consumer.SecurityStamp = Guid.NewGuid().ToString();
                consumer.MustChangePassword = true;
                consumer.TemporaryPasswordExpiresAt = DateTime.UtcNow.AddDays(TemporaryPasswordValidityDays);

                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(consumer.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling ResetConsumerPasswordCommand for {ConsumerId}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }

        // Sent only after the transaction commits -- same ordering rule as the Hangfire enqueue in
        // ExportEstimationCommandHandler: never let a side effect fire for a change that might
        // still roll back. Its own try/catch is deliberately separate from the one above: the
        // password change already committed by this point, so an email failure here must not be
        // reported back as if the whole reset failed (an admin retrying would just be resetting an
        // already-reset password) -- it's logged and surfaced in the response message instead.
        try
        {
            var html = ConsumerEmailTemplateRenderer.RenderTemporaryPasswordEmail(command.Request.NewPassword, TemporaryPasswordValidityDays);
            await _emailSender.SendAsync(consumer.Email, "Your password has been reset", html, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Password was reset for consumer {ConsumerId}, but the notification email failed to send.", command.Id);
            response.Ok("Password reset, but the notification email could not be sent. Please tell the consumer their new password directly.");
        }

        return response;
    }
}
