using System.Reflection;
using CmsBlazor.Core.Enums;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Core.Abstracts;
public abstract class BasePaginatedSearchCriteria<TSortField>
where TSortField : struct, Enum
{
    private int _pageNumber = 1;
    public int PageNumber 
    { 
        get => _pageNumber; 
        set => _pageNumber = value < 1 ? 1 : value;
    }

    private int _pageSize = 25;
    public int PageSize { 
        get => _pageSize; 
        set => _pageSize = value < 25 ? 25 : value;
    }
    public string SearchTerm { get; set; }

    public SortDirection SortDirection { get; set; } = SortDirection.Descending; // Default to descending

    public TSortField SortByField { get; set; } = Enum.TryParse<TSortField>(nameof(IEntityIdentifier.ModifiedDate), out var defaultSortField) ? defaultSortField : throw new ArgumentException($"The enum type '{typeof(TSortField).Name}' must contain a value named '{nameof(IEntityIdentifier.ModifiedDate)}'."); // Default to the first enum value

    public DateTime? CreatedDateFrom { get; set; }
    public DateTime? CreatedDateTo { get; set; }
    public DateTime? ModifiedDateFrom { get; set; }
    public DateTime? ModifiedDateTo { get; set; }

    private static IDictionary<TSortField,PropertyInfo> _sortFieldMapping;

    protected BasePaginatedSearchCriteria()
    {
        _sortFieldMapping ??= PopulateSortFieldMapping().ToDictionary();
    }

    public PropertyInfo GetSortFieldInfoBy(TSortField sortByField)
    {
        if (_sortFieldMapping.TryGetValue(sortByField, out var propertyInfo))
        {
            return propertyInfo;
        }
        throw new ArgumentException($"No mapping found for sort field: {sortByField}");
    }

    protected abstract (TSortField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping();

    protected PropertyInfo GetEntityPropertyInfo<TEntity>(string propertyName)
    where TEntity : IEntityIdentifier
    {
        var type = typeof(TEntity);
        // Type.GetProperty on an interface only searches members declared directly on it, not
        // members inherited from interfaces it extends (e.g. IEntityIdentifier : IAuditable) — so
        // fall back to scanning its interfaces for interface TEntity types.
        var property = type.GetProperty(propertyName)
            ?? type.GetInterfaces().Select(i => i.GetProperty(propertyName)).FirstOrDefault(p => p != null);
        return property ?? throw new ArgumentException($"Property '{propertyName}' not found on type '{type.Name}'.");
    }

    private (TSortField SortField, PropertyInfo PropertyInfo)[] PopulateSortFieldMapping()
    {
        if (!Enum.TryParse<TSortField>(nameof(IEntityIdentifier.CreatedDate), out var createdDateEnum))
        {
            throw new ArgumentException($"The enum type '{typeof(TSortField).Name}' must contain a value named '{nameof(IEntityIdentifier.CreatedDate)}'.");
        }
        if (!Enum.TryParse<TSortField>(nameof(IEntityIdentifier.ModifiedDate), out var modifiedDateEnum))
        {
            throw new ArgumentException($"The enum type '{typeof(TSortField).Name}' must contain a value named '{nameof(IEntityIdentifier.ModifiedDate)}'.");
        }

        return InitializeSortFieldMapping()
               .Concat( // Call the derived class's implementation to ensure any additional fields are included in the mapping
                [
                    (createdDateEnum, GetEntityPropertyInfo<IEntityIdentifier>(nameof(IEntityIdentifier.CreatedDate))),
                    (modifiedDateEnum, GetEntityPropertyInfo<IEntityIdentifier>(nameof(IEntityIdentifier.ModifiedDate)))
                ]).ToArray();
    }
}