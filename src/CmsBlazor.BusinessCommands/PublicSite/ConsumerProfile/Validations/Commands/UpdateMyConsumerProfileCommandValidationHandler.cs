using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Validations.Commands;

// The caller's own consumer row is still there.
public class UpdateMyConsumerProfileCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateMyConsumerProfileCommand, ConsumerProfileResponse>
{
    private readonly IConsumerUnitOfWork<ConsumerIdentityEntity> _consumerUnitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public UpdateMyConsumerProfileCommandValidationHandler(
        IConsumerUnitOfWork<ConsumerIdentityEntity> consumerUnitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        UpdateMyConsumerProfileCommand command)
        : base(command)
    {
        _consumerUnitOfWork = consumerUnitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<ConsumerProfileResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => await _consumerUnitOfWork.ConsumerRepository.Query.AnyAsync(c => c.Id == _identityContext.CurrentUser.Id && !c.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", ConsumerProfileCommandHandlerErrorCodes.NotFound);
}
