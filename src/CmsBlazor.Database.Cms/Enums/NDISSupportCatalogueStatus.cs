using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Single-member by design, not an oversight — this codebase only imports the NDIS Support
// Catalogue's "Current Support Items" sheet (see NDISSupportCatalogueImportProcessor); the Legacy
// sheet is out of scope and not modeled.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCatalogueStatus
{
    [Description("Current")]
    Current
}
