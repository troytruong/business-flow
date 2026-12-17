using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Validations.Queries;

// The support category exists.
public class GetNDISSupportCategoryByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetNDISSupportCategoryByIdQuery, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetNDISSupportCategoryByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetNDISSupportCategoryByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportCategoryResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support category not found.", NDISSupportCategoryQueryHandlerErrorCodes.NotFound);
}
