using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Validations.Commands;

// SupportCategoryNumber is unique.
public class CreateNDISSupportCategoryCommandValidationHandler : BaseCommandHandlerDataValidation<CreateNDISSupportCategoryCommand, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateNDISSupportCategoryCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateNDISSupportCategoryCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISSupportCategoryResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query.AnyAsync(c => c.SupportCategoryNumber == _command.Request.SupportCategoryNumber, cancellationToken)
            ? Response.Fail("A support category with this SupportCategoryNumber already exists.", NDISSupportCategoryCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();
}
