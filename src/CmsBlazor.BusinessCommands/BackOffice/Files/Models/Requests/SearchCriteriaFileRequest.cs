using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Requests;

public sealed class SearchCriteriaFileRequest : BasePaginatedSearchCriteria<FileSortByField>
{
    protected override (FileSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (FileSortByField.FileName, GetEntityPropertyInfo<FileEntity>(nameof(FileEntity.FileName))),
            (FileSortByField.SizeInBytes, GetEntityPropertyInfo<FileEntity>(nameof(FileEntity.SizeInBytes)))
        ];
    }
}
