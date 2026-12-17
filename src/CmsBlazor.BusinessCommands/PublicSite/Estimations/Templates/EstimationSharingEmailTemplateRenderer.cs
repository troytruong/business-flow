using System.Net;
using System.Reflection;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Templates;

// Loads the invite email template (Templates/EmailContents/EstimationSharingInvite.html,
// embedded resource) and fills its {{PLACEHOLDER}} tokens -- same technique as
// ConsumerEmailTemplateRenderer. OwnerName/ConsumerEmail
// are consumer-supplied, so both are HTML-encoded before substitution; RegisterUrl/DeclineUrl are
// built by InviteSharedConsumerCommandHandler itself from configured base URL + its own
// query-string encoding, not encoded again here (neither is user-supplied HTML).
public static class EstimationSharingEmailTemplateRenderer
{
    private static readonly string InviteTemplate = ReadEmbeddedTemplate("EstimationSharingInvite.html");

    public static string RenderInviteEmail(string ownerName, string consumerEmail, string registerUrl, string declineUrl)
    {
        return InviteTemplate
            .Replace("{{OWNER_NAME}}", Encode(ownerName))
            .Replace("{{CONSUMER_EMAIL}}", Encode(consumerEmail))
            .Replace("{{REGISTER_URL}}", registerUrl)
            .Replace("{{DECLINE_URL}}", declineUrl);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string ReadEmbeddedTemplate(string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var fullName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));
        using var stream = assembly.GetManifestResourceStream(fullName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
