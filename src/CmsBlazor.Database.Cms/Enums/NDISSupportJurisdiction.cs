using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// The 8 states/territories plus the 2 remote-loading zones the NDIS catalogue prices separately.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportJurisdiction
{
    [Description("Australian Capital Territory")]
    ACT,
    [Description("New South Wales")]
    NSW,
    [Description("Northern Territory")]
    NT,
    [Description("Queensland")]
    QLD,
    [Description("South Australia")]
    SA,
    [Description("Tasmania")]
    TAS,
    [Description("Victoria")]
    VIC,
    [Description("Western Australia")]
    WA,
    [Description("Remote")]
    Remote,
    [Description("Very Remote")]
    VeryRemote
}
