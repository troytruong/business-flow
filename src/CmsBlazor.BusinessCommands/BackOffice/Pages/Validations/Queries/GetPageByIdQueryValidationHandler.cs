using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Validations.Queries;

public class GetPageByIdQueryValidationHandler 
: BaseCommandHandlerDataValidation<GetPageByIdQuery, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    public GetPageByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, 
        GetPageByIdQuery query):base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistingPageAsync))]
    private async Task<PageResponse> ValidateExistingPageAsync(CancellationToken cancellationToken)
    {        
        var existingPage = await _unitOfWork.PageRepository
            .Query
            .AsNoTracking()
            .QueryById(_command.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingPage == null)
        {
            return Response.Fail("Page not found.", PageQueryHandlerErrorCodes.NotFound);
        }

        return Response.Ok();
    }
}