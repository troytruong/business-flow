using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Validations.Commands;

// Its SupportItemNumber is unique, and its registration group and support category exist.
public class CreateNDISSupportItemCommandValidationHandler : BaseCommandHandlerDataValidation<CreateNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateNDISSupportItemCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateNDISSupportItemCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISSupportItemResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(i => i.SupportItemNumber == _command.Request.SupportItemNumber, cancellationToken)
            ? Response.Fail("A support item with this SupportItemNumber already exists.", NDISSupportItemCommandHandlerErrorCodes.CreationFailed)
            : Response.Ok();

    [CommandDataValidationMethod(2, nameof(ValidateRegistrationGroupExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateRegistrationGroupExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query.AnyAsync(g => g.Id == _command.Request.NDISRegistrationGroupId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("NDISRegistrationGroupId does not reference an existing registration group.", NDISSupportItemCommandHandlerErrorCodes.ValidationFailed);

    [CommandDataValidationMethod(3, nameof(ValidateSupportCategoryExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateSupportCategoryExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query.AnyAsync(c => c.Id == _command.Request.NDISSupportCategoryId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("NDISSupportCategoryId does not reference an existing support category.", NDISSupportItemCommandHandlerErrorCodes.ValidationFailed);
}
