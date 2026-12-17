using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Names the table a CampaignTriggerEvent's SourceId points into (no foreign key: the source may
// live in another database, like the consumer of a registration).
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignTriggerSourceType
{
    // A consumer in cms_consumer -- the source of a ConsumerRegistered event.
    Consumer
}
