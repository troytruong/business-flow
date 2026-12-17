using System.Text.RegularExpressions;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.E2E.Tests.Infrastructure;
using CmsBlazor.PublicSite.Security.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.PublicSite.FunctionTests;

// Calls ConsumerPasswordResetService directly against real Postgres, with FakeEmailSender
// standing in for SMTP -- the ONLY way to exercise the forgot-password flow's success paths, since
// the OTPs/reset link are only ever "delivered" by email and E2EFixture (HTTP-only) has no way to
// intercept one. PublicSiteAuthControllerTests (E2E) covers the same endpoints' routing/scope/
// wrong-code rejection over real HTTP instead.
[Collection("FunctionTest")]
public sealed class ConsumerPasswordResetServiceTests
{
    private readonly FunctionTestFixture _fx;

    public ConsumerPasswordResetServiceTests(FunctionTestFixture fixture) => _fx = fixture;

    [Fact]
    public async Task Full_forgot_password_flow_lets_a_consumer_set_a_new_password()
    {
        var email = $"e2e-fnpwreset-{Guid.NewGuid():N}@example.com";
        const string newPassword = "BrandNewPassw0rd!1";
        await CreateConsumerAsync(email, "OriginalPassw0rd!1");

        // Step 1: request the first OTP.
        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            await service.RequestForgotPasswordOtpAsync(email);
        }
        var firstOtpEmail = _fx.EmailSender.LastEmailTo(email);
        Assert.NotNull(firstOtpEmail);
        Assert.Equal("Your verification code", firstOtpEmail!.Subject);
        var firstOtp = ExtractOtp(firstOtpEmail.HtmlBody);

        // Step 2: verify it -- success sends the reset-password LINK email.
        string resetToken;
        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var result = await service.VerifyForgotPasswordOtpAsync(email, firstOtp);
            Assert.True(result.Success);
        }
        var linkEmail = _fx.EmailSender.LastEmailTo(email);
        Assert.NotNull(linkEmail);
        Assert.Equal("Reset your password", linkEmail!.Subject);
        resetToken = ExtractResetToken(linkEmail.HtmlBody);

        // Step 3: the browser lands on the reset page -- request the second, confirmation OTP.
        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var result = await service.RequestPasswordResetConfirmationOtpAsync(email, resetToken);
            Assert.True(result.Success);
        }
        var secondOtpEmail = _fx.EmailSender.LastEmailTo(email);
        Assert.NotNull(secondOtpEmail);
        var secondOtp = ExtractOtp(secondOtpEmail!.HtmlBody);
        Assert.NotEqual(firstOtp, secondOtp); // independent codes per step -- see ConsumerOtpPurpose

        // Step 4: confirm with the second OTP + the token from step 2's link.
        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var result = await service.ConfirmPasswordResetAsync(email, resetToken, secondOtp, newPassword);
            Assert.True(result.Success);
        }

        // Assert on read-back state, not just "it didn't throw".
        using (var scope = _fx.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ConsumerIdentityEntity>>();
            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            Assert.True(await userManager.CheckPasswordAsync(user!, newPassword));
            Assert.False(await userManager.CheckPasswordAsync(user!, "OriginalPassw0rd!1"));
        }
    }

    [Fact]
    public async Task Unknown_email_never_sends_anything()
    {
        var email = $"e2e-fnpwreset-unknown-{Guid.NewGuid():N}@example.com";

        using var scope = _fx.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
        await service.RequestForgotPasswordOtpAsync(email);

        Assert.Null(_fx.EmailSender.LastEmailTo(email));
    }

    [Fact]
    public async Task Verifying_the_wrong_otp_fails_and_leaves_the_real_one_usable()
    {
        var email = $"e2e-fnpwreset-wrongotp-{Guid.NewGuid():N}@example.com";
        await CreateConsumerAsync(email, "OriginalPassw0rd!1");

        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            await service.RequestForgotPasswordOtpAsync(email);
        }
        var realOtp = ExtractOtp(_fx.EmailSender.LastEmailTo(email)!.HtmlBody);

        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var wrongResult = await service.VerifyForgotPasswordOtpAsync(email, "000000");
            Assert.False(wrongResult.Success);
        }

        // The wrong guess must not have consumed the real, still-valid code.
        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var correctResult = await service.VerifyForgotPasswordOtpAsync(email, realOtp);
            Assert.True(correctResult.Success);
        }
    }

    [Fact]
    public async Task Reusing_an_already_consumed_otp_fails()
    {
        var email = $"e2e-fnpwreset-replay-{Guid.NewGuid():N}@example.com";
        await CreateConsumerAsync(email, "OriginalPassw0rd!1");

        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            await service.RequestForgotPasswordOtpAsync(email);
        }
        var otp = ExtractOtp(_fx.EmailSender.LastEmailTo(email)!.HtmlBody);

        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var firstUse = await service.VerifyForgotPasswordOtpAsync(email, otp);
            Assert.True(firstUse.Success);
        }

        using (var scope = _fx.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IConsumerPasswordResetService>();
            var replay = await service.VerifyForgotPasswordOtpAsync(email, otp);
            Assert.False(replay.Success);
        }
    }

    private async Task CreateConsumerAsync(string email, string password)
    {
        using var scope = _fx.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ConsumerIdentityEntity>>();
        // ClientId has a NOT NULL + UNIQUE constraint but UserManager.CreateAsync doesn't set it
        // (only CreateConsumerCommandHandler/PublicSiteAuthController.Register do, via
        // GenerateNextConsumerClientIdAsync) -- a random value is all this test needs, since ClientId
        // generation itself isn't what's under test here. Randomized, not a fixed literal: the
        // FunctionTest database is shared and never reset between tests (see the e2e-function-test
        // skill), so a fixed value would collide with every other consumer this test class creates.
        var user = new ConsumerIdentityEntity
        {
            UserName = email,
            Email = email,
            FullName = "Function Test Consumer",
            ClientId = $"ATS-TEST-{Guid.NewGuid():N}"[..32]
        };
        var result = await userManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    private static string ExtractOtp(string html)
    {
        var match = Regex.Match(html, "class=\"otp-code\">(\\d{6})<");
        Assert.True(match.Success, $"Could not find a 6-digit OTP in email body:\n{html}");
        return match.Groups[1].Value;
    }

    private static string ExtractResetToken(string html)
    {
        var match = Regex.Match(html, "href=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find a reset link in email body:\n{html}");
        var resetUrl = match.Groups[1].Value;

        var query = QueryHelpers.ParseQuery(new Uri(resetUrl).Query);
        Assert.True(query.TryGetValue("token", out var token), $"Reset link had no token query parameter: {resetUrl}");
        return token!;
    }
}
