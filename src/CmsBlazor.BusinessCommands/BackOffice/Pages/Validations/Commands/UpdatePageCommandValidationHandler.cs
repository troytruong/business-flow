using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Pages.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.Extensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Validations.Commands;

// The page must exist, and its new title must not collide with ANOTHER page's slug.
public class UpdatePageCommandValidationHandler 
: BaseCommandHandlerDataValidation<UpdatePageCommand, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    public UpdatePageCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, 
        UpdatePageCommand command): base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePageExistsAsync))]
    private async Task<PageResponse> ValidatePageExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.PageRepository.Query.AnyAsync(p => p.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Page not found.", PageCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(2, nameof(ValidateUniqueSlugAsync))]
    private async Task<PageResponse> ValidateUniqueSlugAsync(CancellationToken cancellationToken)
    {
        var slug = _command.Request.Title.GenerateSlug();
        var existingPageWithSlug = await _unitOfWork.PageRepository
                                                    .Query
                                                    .QueryBySlug(slug)
                                                    .FirstOrDefaultAsync(cancellationToken);
        if (existingPageWithSlug != null && existingPageWithSlug.Id != _command.Id)
        {
             return Response.Fail("A page with the same title already exists.", PageCommandHandlerErrorCodes.UpdateFailed);
        }

        return Response.Ok();
    }
}