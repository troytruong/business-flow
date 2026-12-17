using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.Extensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Validations.Commands;

// A new page's title must not collide with an existing page's slug.
public class CreatePageCommandValidationHandler 
: BaseCommandHandlerDataValidation<CreatePageCommand, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    public CreatePageCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, 
        CreatePageCommand command):base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistingPageAsync))]
    private async Task<PageResponse> ValidateExistingPageAsync(CancellationToken cancellationToken)
    {
        var slugUrl = _command.Request.Title.GenerateSlug();
        var existingPage = await _unitOfWork.PageRepository.Query
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Slug == slugUrl, cancellationToken);

        if (existingPage != null)
        {
            return Response.Fail("A page with the same title already exists.", PageCommandHandlerErrorCodes.CreationFailed);
        }

        return Response.Ok();
    }
}