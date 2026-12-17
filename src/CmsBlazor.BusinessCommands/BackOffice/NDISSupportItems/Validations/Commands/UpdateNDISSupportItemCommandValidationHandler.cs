using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Validations.Commands;

// It exists, its new SupportItemNumber isn't another's, and its registration group and support category exist.
public class UpdateNDISSupportItemCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateNDISSupportItemCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateNDISSupportItemCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query.AnyAsync(i => i.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Support item not found.", NDISSupportItemCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateNumberIsFreeAsync))]
    private async Task<NDISSupportItemResponse> ValidateNumberIsFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportItemRepository.Query
                .AnyAsync(i => i.SupportItemNumber == _command.Request.SupportItemNumber && i.Id != _command.Id, cancellationToken)
            ? Response.Fail("A support item with this SupportItemNumber already exists.", NDISSupportItemCommandHandlerErrorCodes.UpdateFailed)
            : Response.Ok();

    [CommandDataValidationMethod(3, nameof(ValidateRegistrationGroupExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateRegistrationGroupExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISRegistrationGroupRepository.Query.AnyAsync(g => g.Id == _command.Request.NDISRegistrationGroupId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("NDISRegistrationGroupId does not reference an existing registration group.", NDISSupportItemCommandHandlerErrorCodes.ValidationFailed);

    [CommandDataValidationMethod(4, nameof(ValidateSupportCategoryExistsAsync))]
    private async Task<NDISSupportItemResponse> ValidateSupportCategoryExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.NDISSupportCategoryRepository.Query.AnyAsync(c => c.Id == _command.Request.NDISSupportCategoryId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("NDISSupportCategoryId does not reference an existing support category.", NDISSupportItemCommandHandlerErrorCodes.ValidationFailed);
}
