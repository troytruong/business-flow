using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryHandlers;

// The calling consumer's own credits -- what the estimate tool checks against the estimation price.
public class GetMyCreditQueryHandler : IRequestHandler<GetMyCreditQuery, MyCreditResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetMyCreditQueryHandler> _logger;

    public GetMyCreditQueryHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetMyCreditQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<MyCreditResponse> Handle(GetMyCreditQuery query, CancellationToken cancellationToken)
    {
        var response = new MyCreditResponse();
        try
        {
            // Inside the try: CurrentUser throws when there is no HttpContext.
            var consumerId = _identityContext.CurrentUser.Id;

            var credit = await _unitOfWork.CreditRepository.Query
                .AsNoTracking()
                .Where(c => c.OwnerId == consumerId && c.OwnerType == PartyType.Consumer)
                .Select(c => new MyCreditItemResult
                {
                    Balance = c.Balance,
                    Reserved = c.Reserved,
                    Available = c.Balance - c.Reserved
                })
                .FirstOrDefaultAsync(cancellationToken);

            // Never credited is a normal state, not an error.
            response.Data = credit ?? new MyCreditItemResult();
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetMyCreditQuery");
            return response.Fail("An error occurred while processing the request.", CreditQueryHandlerErrorCodes.InternalError);
        }
    }
}
