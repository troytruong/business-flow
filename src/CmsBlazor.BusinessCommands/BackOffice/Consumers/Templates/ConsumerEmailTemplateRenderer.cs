using System.Reflection;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Templates;

// Loads the admin-reset-password email template (Templates/EmailContents/TemporaryPassword.html,
// embedded resource) and fills its {{PLACEHOLDER}} tokens -- same technique as
// EstimationExportHtmlRenderer's embedded-template loading.
public static class ConsumerEmailTemplateRenderer
{
    private static readonly string TemporaryPasswordTemplate = ReadEmbeddedTemplate("TemporaryPassword.html");

    public static string RenderTemporaryPasswordEmail(string temporaryPassword, int expiryDays)
    {
        return TemporaryPasswordTemplate
            .Replace("{{TEMPORARY_PASSWORD}}", temporaryPassword)
            .Replace("{{EXPIRY_DAYS}}", expiryDays.ToString());
    }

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
