using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// The 4 official NDIS plan budget categories every support category rolls up into -- see
// NDISSupportBudgetTypeEntity/NDISSupportBudgetTypeCategoryEntity, seeded from support-budget.csv.
// [Description] here mirrors NDISSupportBudgetTypeEntity.Name (the actual runtime source of the
// display label shown in the app, seeded from that same CSV) -- kept in sync by hand since the two
// are independent, but this member-level attribute is what NDISSupportCatalogueImportProcessorTests
// and any other purely in-code consumer reads without a DB round trip.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportBudgetType
{
    [Description("Core")]
    Core,
    [Description("Capacity Building")]
    CapacityBuilding,
    [Description("Capital")]
    Capital,
    [Description("Recurring")]
    Recurring
}
