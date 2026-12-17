using CmsBlazor.BusinessCommands.PublicSite.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Validations.Queries;

public class GetPageByIdQueryValidationHandler 
: BaseCommandHandlerDataValidation<GetPageByIdQuery, PageResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    public GetPageByIdQueryValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork, 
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