using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;

public sealed class SearchCriteriaEstimationRequest : BasePaginatedSearchCriteria<EstimationSortByField>
{
    // None of these are part of the shared base criteria (that only covers created/modified date
    // ranges) — they let My Estimates filter server-side, page by page, instead of fetching every
    // owned/assigned estimation up front and filtering in the browser.
    public bool? IsFavourite { get; set; }

    // Substring match against AliasName -- see EstimationQueryHandlerExtensions.
    public string AliasName { get; set; }

    // Matches an estimation with at least one line in this jurisdiction.
    public NDISSupportJurisdiction? Jurisdiction { get; set; }

    // Matches an estimation with at least one line whose support item belongs to this category --
    // needs a lookup against the catalogue's own NDISSupportItem/NDISSupportCategory tables, so it's
    // applied in GetMyEstimationsQueryHandler itself rather than the entity-only extension method.
    public int? SupportCategoryNumber { get; set; }

    // Substring match against an assigned consumer's email (including still-pending invites).
    public string InvitedEmail { get; set; }

    protected override (EstimationSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return [];
    }
}
