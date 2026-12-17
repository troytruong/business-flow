using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Validations.Queries;

// The support item exists.
public class GetNDISSupportItemByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetNDISSupportItemByIdQuery, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetNDISSupportItemByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetNDISSupportItemByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support item not found.", NDISSupportItemQueryHandlerErrorCodes.NotFound);
}
