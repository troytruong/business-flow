using System.Collections.Concurrent;
using CmsBlazor.Integration.Smtp.Interfaces;

namespace CmsBlazor.E2E.Tests.Infrastructure;

public sealed record SentEmail(string ToEmail, string Subject, string HtmlBody);

// Test double for IEmailSender, registered as a singleton in FunctionTestFixture so a function
// test can drive an OTP-gated flow (ConsumerPasswordResetService) end to end in-process: capture
// the "sent" email instead of actually mailing it, then pull the OTP/reset link back out of its
// HTML body. This is the only way to exercise those flows' success paths at all -- E2EFixture has
// no email interception, so its HTTP-level tests can only cover the wrong-code/garbage-token
// rejection paths.
public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sentEmails = new();

    public IReadOnlyCollection<SentEmail> SentEmails => _sentEmails.ToArray();

    public Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        _sentEmails.Enqueue(new SentEmail(toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }

    public SentEmail? LastEmailTo(string toEmail) =>
        _sentEmails.Where(e => e.ToEmail == toEmail).LastOrDefault();
}
