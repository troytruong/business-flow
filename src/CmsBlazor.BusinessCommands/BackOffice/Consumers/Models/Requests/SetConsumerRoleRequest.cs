using System.ComponentModel.DataAnnotations;
using CmsBlazor.PublicSite.Security.Enums;
namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

// A plain string, not CmsBlazor.PublicSite.Security.Enums.ConsumerRoles -- BusinessCommands has no
// project reference to either domain's *.Security project (only the base CmsBlazor.Security), and
// this feature is reached from BackOffice.WebApi, so pulling in a PublicSite-specific type here
// would run the dependency the wrong way. ConsumerRequestValidation checks it against the same
// role names by hand instead.
public class SetConsumerRoleRequest
{
    // The three roles a BackOffice admin may assign a consumer -- a consumer holds exactly one of
    // them at a time, so SetConsumerRoleCommandHandler clears whichever they hold before adding the
    // new one. Role NAMES (ASP.NET Identity stores names), taken from ConsumerRoles so a typo is a
    // compile error.
    public static readonly string[] AssignableRoles =
    [
        nameof(ConsumerRoles.NDISParticipant),
        nameof(ConsumerRoles.NDISProvider),
        nameof(ConsumerRoles.NDISSupportCoordinator)
    ];

    [AllowedValues(
        nameof(ConsumerRoles.NDISParticipant), nameof(ConsumerRoles.NDISProvider), nameof(ConsumerRoles.NDISSupportCoordinator),
        ErrorMessage = "Role must be one of: NDISParticipant, NDISProvider, NDISSupportCoordinator.")]
    public string Role { get; set; } = string.Empty;
}
