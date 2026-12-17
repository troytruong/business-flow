using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;

public sealed class SearchCriteriaUserRequest : BasePaginatedSearchCriteria<UserSortByField>
{
    protected override (UserSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (UserSortByField.FullName, GetEntityPropertyInfo<BackOfficeIdentityEntity>(nameof(BackOfficeIdentityEntity.FullName))),
            (UserSortByField.Email, GetEntityPropertyInfo<BackOfficeIdentityEntity>(nameof(BackOfficeIdentityEntity.Email)))
        ];
    }
}
