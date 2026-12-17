using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryExtensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryHandlers;

// Merges ConsumerAdminContactConsentHistoryEntity and ConsumerPrivacyPolicyConsentHistoryEntity --
// two separate tables (see ConsumerConsentHistoryEntityBase) -- into one chronological list. Reads
// the two history repositories directly rather than through IConsumerUnitOfWork: this is a pure
// read with no transaction to coordinate, and both repositories are already registered as
// standalone scoped services (same reasoning HangFireJobs' handlers use to inject IHangFireService
// directly).
public class GetConsumerConsentHistoryQueryHandler :
    BasePaginatedHandler<ConsumerConsentHistoryItemResult, ConsumerConsentHistoryPaginatedResponse>,
    IRequestHandler<GetConsumerConsentHistoryQuery, ConsumerConsentHistoryPaginatedResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerAdminContactConsentHistoryRepository<BackOfficeIdentityEntity> _adminContactHistoryRepository;
    private readonly IConsumerPrivacyPolicyConsentHistoryRepository<BackOfficeIdentityEntity> _privacyPolicyHistoryRepository;
    private readonly ILogger<GetConsumerConsentHistoryQueryHandler> _logger;

    public GetConsumerConsentHistoryQueryHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerAdminContactConsentHistoryRepository<BackOfficeIdentityEntity> adminContactHistoryRepository,
        IConsumerPrivacyPolicyConsentHistoryRepository<BackOfficeIdentityEntity> privacyPolicyHistoryRepository,
        ILogger<GetConsumerConsentHistoryQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _adminContactHistoryRepository = adminContactHistoryRepository;
        _privacyPolicyHistoryRepository = privacyPolicyHistoryRepository;
        _logger = logger;
    }

    public async Task<ConsumerConsentHistoryPaginatedResponse> Handle(GetConsumerConsentHistoryQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            // Each consent type is its own table, so the page is cut from the merged rows in memory --
            // one consumer's consent history is a handful of rows. Each table's rows are materialized
            // first (an enum-to-string column conversion can't be combined with a further .ToString()
            // inside the same server-translated projection), then mapped to the shared DTO.
            var adminContact = _adminContactHistoryRepository.Query.AsNoTracking().Where(h => h.ConsumerId == query.ConsumerId);
            var privacyPolicy = _privacyPolicyHistoryRepository.Query.AsNoTracking().Where(h => h.ConsumerId == query.ConsumerId);
            var totalCount = await adminContact.CountAsync(cancellationToken) + await privacyPolicy.CountAsync(cancellationToken);

            var rows = new List<ConsumerConsentHistoryItemResult>();
            if (criteria.ConsentType is null or ConsumerConsentType.AdminContact)
            {
                rows.AddRange((await adminContact.BuildQueryWithSearchCriteria(criteria).ToListAsync(cancellationToken))
                    .Select(h => h.ToConsentHistoryItemResult(ConsumerConsentType.AdminContact)));
            }

            if (criteria.ConsentType is null or ConsumerConsentType.PrivacyPolicy)
            {
                rows.AddRange((await privacyPolicy.BuildQueryWithSearchCriteria(criteria).ToListAsync(cancellationToken))
                    .Select(h => h.ToConsentHistoryItemResult(ConsumerConsentType.PrivacyPolicy)));
            }

            if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
            {
                var term = criteria.SearchTerm.Trim();
                rows = rows
                    .Where(h => h.ConsentType.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || h.Status.Contains(term, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            Func<ConsumerConsentHistoryItemResult, DateTime> sortKey = criteria.SortByField switch
            {
                ConsumerConsentHistorySortByField.InteractionDate => h => h.InteractionDate,
                ConsumerConsentHistorySortByField.ModifiedDate => h => h.ModifiedDate ?? h.CreatedDate,
                _ => h => h.CreatedDate
            };
            var items = (criteria.SortDirection == SortDirection.Ascending ? rows.OrderBy(sortKey) : rows.OrderByDescending(sortKey))
                .Skip((criteria.PageNumber - 1) * criteria.PageSize)
                .Take(criteria.PageSize)
                .ToList();
            return await ToResponseAsync(items, totalCount, rows.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetConsumerConsentHistoryQuery for {ConsumerId}", query.ConsumerId);
            return Response.Fail("An error occurred while processing the request.", ConsumerQueryHandlerErrorCodes.InternalError);
        }
    }
}
