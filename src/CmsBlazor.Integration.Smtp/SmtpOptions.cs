namespace CmsBlazor.Integration.Smtp;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    // TLS/STARTTLS -- disabled for local dev against a plain SMTP catcher (e.g. Mailpit).
    public bool EnableSsl { get; set; } = true;

    // Left empty for a dev SMTP catcher that accepts unauthenticated connections.
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}
