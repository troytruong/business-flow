namespace CmsBlazor.PublicSite.Security.Enums;
public enum ConsumerRoles
{
    // Default role for every self-registered consumer (PublicSiteAuthController.Register) and
    // every BackOffice-created consumer (CreateConsumerCommandHandler). Owns/manages its own
    // estimates and can also be assigned to another consumer's estimate -- see
    // EstimationSharedConsumerEntity.
    NDISParticipant,

    NDISProvider,

    NDISSupportCoordinator
}
