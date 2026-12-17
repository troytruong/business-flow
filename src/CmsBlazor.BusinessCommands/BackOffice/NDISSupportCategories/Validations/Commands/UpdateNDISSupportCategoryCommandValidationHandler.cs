using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Validations.Commands;

// It exists, and its new SupportCategoryNumber isn't another's.
public class UpdateNDISSupportCategoryCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateNDISSupportCategoryCommand, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateNDISSupportCategoryCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateNDISSupportCategoryCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportCategoryResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support category not found.", NDISSupportCategoryCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISSupportCategoryResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query
                .AnyAsync(c => c.SupportCategoryNumber == _command.Request.SupportCategoryNumber && c.Id != _command.Id, cancellationToken)
            ? Response.Fail("A support category with this SupportCategoryNumber already exists.", NDISSupportCategoryCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();
}
