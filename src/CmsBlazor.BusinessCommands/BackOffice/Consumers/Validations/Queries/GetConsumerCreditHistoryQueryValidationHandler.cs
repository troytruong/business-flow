using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Validations.Queries;

// The consumer exists and isn't deleted.
public class GetConsumerCreditHistoryQueryValidationHandler : BaseCommandHandlerDataValidation<GetConsumerCreditHistoryQuery, ConsumerCreditHistoryPaginatedResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetConsumerCreditHistoryQueryValidationHandler(
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetConsumerCreditHistoryQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateConsumerExistsAsync))]
    private async Task<ConsumerCreditHistoryPaginatedResponse> ValidateConsumerExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.ConsumerRepository.Query.AnyAsync(c => c.Id == _command.ConsumerId && !c.IsDeleted, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Consumer not found.", ConsumerQueryHandlerErrorCodes.NotFound);
}
