using System.Reflection;

namespace CmsBlazor.PublicSite.Security.Extensions;

// Loads the two forgot-password email templates (Templates/EmailContents/*.html, embedded
// resources) and fills their {{PLACEHOLDER}} tokens via plain string substitution -- same
// technique as EstimationExportHtmlRenderer's embedded-template loading.
public static class EmailTemplateRenderer
{
    private static readonly string OtpCodeTemplate = ReadEmbeddedTemplate("OtpCode.html");
    private static readonly string ResetPasswordLinkTemplate = ReadEmbeddedTemplate("ResetPasswordLink.html");

    public static string RenderOtpCodeEmail(string heading, string introText, string otpCode, int expiryMinutes)
    {
        return OtpCodeTemplate
            .Replace("{{HEADING}}", heading)
            .Replace("{{INTRO_TEXT}}", introText)
            .Replace("{{OTP_CODE}}", otpCode)
            .Replace("{{EXPIRY_MINUTES}}", expiryMinutes.ToString());
    }

    public static string RenderResetPasswordLinkEmail(string resetUrl, int expiryMinutes)
    {
        return ResetPasswordLinkTemplate
            .Replace("{{RESET_URL}}", resetUrl)
            .Replace("{{EXPIRY_MINUTES}}", expiryMinutes.ToString());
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
