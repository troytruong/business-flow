using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Commons;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.Cms.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryHandlers;

// Every campaign, newest first, each with its rules and totals.
public class GetCampaignsQueryHandler :
    BasePaginatedHandler<CampaignItemResult, CampaignPaginatedResponse>,
    IRequestHandler<GetCampaignsQuery, CampaignPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetCampaignsQueryHandler> _logger;

    public GetCampaignsQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<GetCampaignsQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CampaignPaginatedResponse> Handle(GetCampaignsQuery query, CancellationToken cancellationToken)
    {
        var criteria = query.CriteriaRequest;
        try
        {
            var queryable = _unitOfWork.CampaignRepository.Query.AsNoTracking();
            var totalCount = await queryable.CountAsync(cancellationToken);
            queryable = queryable.BuildQueryWithSearchCriteria(criteria);
            var totalFilteredCount = await queryable.CountAsync(cancellationToken);
            var page = queryable
                .ApplyOrderBy(criteria.GetSortFieldInfoBy(criteria.SortByField), criteria.SortDirection)
                .QueryByPaging(offset: (criteria.PageNumber - 1) * criteria.PageSize, limit: criteria.PageSize);
            var items = await page
                .ToItemResultQueryable(
                    _unitOfWork.RewardRedemptionRepository.Query,
                    _unitOfWork.BudgetRepository.Query,
                    _unitOfWork.VariantPriceRepository.OnSale(ProductCodes.Credit, null))
                .ToListAsync(cancellationToken);
            return await ToResponseAsync(items, totalCount, totalFilteredCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetCampaignsQuery");
            return Response.Fail("An error occurred while processing the request.", CampaignQueryHandlerErrorCodes.InternalError);
        }
    }
}

public class GetCampaignByIdQueryHandler : IRequestHandler<GetCampaignByIdQuery, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetCampaignByIdQueryHandler> _logger;

    public GetCampaignByIdQueryHandler(ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<GetCampaignByIdQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(GetCampaignByIdQuery query, CancellationToken cancellationToken)
    {
        var response = new CampaignResponse();
        try
        {
            response.Data = await _unitOfWork.CampaignRepository.Query
                .Where(c => c.Id == query.Id)
                .ToItemResultQueryable(
                    _unitOfWork.RewardRedemptionRepository.Query,
                    _unitOfWork.BudgetRepository.Query,
                    _unitOfWork.VariantPriceRepository.OnSale(ProductCodes.Credit, null))
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetCampaignByIdQuery for {Id}", query.Id);
            return response.Fail("An error occurred while processing the request.", CampaignQueryHandlerErrorCodes.InternalError);
        }
    }
}

// Straight from the registered triggers and CampaignConditionCatalogue -- what the BackOffice rule
// editor is built from.
public class GetCampaignCatalogueQueryHandler : IRequestHandler<GetCampaignCatalogueQuery, CampaignCatalogueResponse>
{
    private readonly CampaignTriggerRegistry _triggers;

    public GetCampaignCatalogueQueryHandler(CampaignTriggerRegistry triggers)
    {
        _triggers = triggers;
    }

    public Task<CampaignCatalogueResponse> Handle(GetCampaignCatalogueQuery query, CancellationToken cancellationToken)
    {
        var response = new CampaignCatalogueResponse
        {
            Data = new CampaignCatalogueItemResult
            {
                Triggers = [.. _triggers.Definitions],
                Fields = CampaignConditionCatalogue.Fields.Values
                    .Select(f => new CampaignConditionFieldItemResult
                    {
                        Field = f.Field,
                        Name = f.Name,
                        ValueKind = f.ValueKind,
                        Operators = f.Operators
                            .Select(o => new CampaignConditionOperatorItemResult
                            {
                                Operator = o,
                                Name = CampaignConditionCatalogue.OperatorName(o),
                                TakesManyValues = CampaignConditionCatalogue.TakesManyValues(o)
                            })
                            .ToList(),
                        Options = [.. f.Options]
                    })
                    .ToList()
            }
        };
        return Task.FromResult(response.Ok("Operation successful."));
    }
}

// A campaign's redemptions, newest first -- a page at a time, narrowed by status and rule.
public class GetRewardRedemptionsQueryHandler : IRequestHandler<GetRewardRedemptionsQuery, RewardRedemptionPaginatedResponse>
{
    private const int DefaultPageSize = 25;
    private const int MaxPageSize = 100;

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetRewardRedemptionsQueryHandler> _logger;

    public GetRewardRedemptionsQueryHandler(ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<GetRewardRedemptionsQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<RewardRedemptionPaginatedResponse> Handle(GetRewardRedemptionsQuery query, CancellationToken cancellationToken)
    {
        var response = new RewardRedemptionPaginatedResponse();
        try
        {
            var all = _unitOfWork.RewardRedemptionRepository.Query
                .AsNoTracking()
                .Where(r => r.CampaignId == query.CampaignId);
            var filtered = all;
            if (query.Status is { } status)
            {
                filtered = filtered.Where(r => r.Status == status);
            }

            if (query.RuleId is { } ruleId)
            {
                filtered = filtered.Where(r => r.RuleId == ruleId);
            }

            var pageNumber = Math.Max(query.PageNumber, 1);
            var pageSize = query.PageSize < 1 ? DefaultPageSize : Math.Min(query.PageSize, MaxPageSize);
            response.Data = new PaginatedResult<RewardRedemptionItemResult>
            {
                TotalCount = await all.CountAsync(cancellationToken),
                TotalFilteredCount = await filtered.CountAsync(cancellationToken),
                Items = await filtered
                    .OrderByDescending(r => r.IssuedAt)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToItemResultQueryable()
                    .ToListAsync(cancellationToken)
            };
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetRewardRedemptionsQuery for campaign {CampaignId}", query.CampaignId);
            return response.Fail("An error occurred while processing the request.", CampaignQueryHandlerErrorCodes.InternalError);
        }
    }
}
