using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;

// A lifecycle move: Draft -activate-> Active -pause-> Paused -resume-> Active; Active/Paused -end-> Ended.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignStatusAction
{
    Activate,
    Pause,
    Resume,
    End
}
