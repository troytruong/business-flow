using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Requests;

public sealed class SearchCriteriaNDISSupportCatalogueImportRequest : BasePaginatedSearchCriteria<NDISSupportCatalogueImportSortByField>
{
    protected override (NDISSupportCatalogueImportSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISSupportCatalogueImportSortByField.FileName, GetEntityPropertyInfo<NDISSupportCatalogueImportEntity>(nameof(NDISSupportCatalogueImportEntity.FileName))),
            (NDISSupportCatalogueImportSortByField.Status, GetEntityPropertyInfo<NDISSupportCatalogueImportEntity>(nameof(NDISSupportCatalogueImportEntity.Status)))
        ];
    }
}
