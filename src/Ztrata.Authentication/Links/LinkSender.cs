using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Mail;

namespace Ztrata.Authentication;

/// <summary>Creates links and emails them, in a job.</summary>
internal sealed class LinkSender<TUser>(
    UserManager<TUser> users,
    LinkTokens tokens,
    AccountMails<TUser> mails,
    IOptions<AuthOptions> options,
    IOptions<MailOptions> mailOptions,
    IServiceProvider services)
    where TUser : class
{
    /// <summary>Throws if the app can't send links, so that this isn't only found out in a job.</summary>
    public void ThrowIfNotReady()
    {
        _ = GetMailer();
        _ = GetBaseUrl();
    }

    public IMailer GetMailer() => services.GetService<IMailer>() ?? throw new InvalidOperationException(
        "The app can't send emails yet. Add options.UseMail() in AddZtrata.");

    public async Task SendAsync(SendPasswordReset job, CancellationToken cancellationToken)
    {
        if (await users.FindByEmailAsync(job.Email) is not { } user || !await users.IsEmailConfirmedAsync(user))
        {
            return;
        }

        // The address that is stored, and not the one that was typed. They can differ in case, which could be another mailbox.
        var email = (await users.GetEmailAsync(user))!;
        var link = await CreateAsync(
            LinkPurpose.ResetPassword, user, email, await users.GetSecurityStampAsync(user), options.Value.ResetPasswordPath, options.Value.ResetLinksLastFor);
        await GetMailer().SendAsync(mails.ResetPassword(user, link), cancellationToken);
    }

    public async Task SendAsync(SendEmailConfirmation job, CancellationToken cancellationToken)
    {
        // The user may have changed since the job was queued.
        if (await users.FindByIdAsync(job.UserId) is not { } user
            || (job.Stamp is null
                ? await users.GetEmailAsync(user) != job.Email || await users.IsEmailConfirmedAsync(user)
                : await users.GetSecurityStampAsync(user) != job.Stamp))
        {
            return;
        }

        var link = await CreateAsync(
            LinkPurpose.ConfirmEmail, user, job.Email, job.Stamp, options.Value.ConfirmEmailPath, options.Value.ConfirmationLinksLastFor);
        await GetMailer().SendAsync(mails.ConfirmEmail(user, link), cancellationToken);
    }

    private async Task<AccountLink> CreateAsync(
        LinkPurpose purpose, TUser user, string email, string? stamp, PathString path, TimeSpan lastsFor)
    {
        var token = tokens.Write(purpose, await users.GetUserIdAsync(user), email, stamp, lastsFor);
        return new(email, $"{GetBaseUrl()}{path.ToUriComponent()}?token={Uri.EscapeDataString(token)}", lastsFor);
    }

    /// <summary>Never taken from the request. Its Host header can be forged, which would send the token to another site.</summary>
    private string GetBaseUrl()
    {
        if (mailOptions.Value.BaseUrl is { } url)
        {
            return url.AbsoluteUri.TrimEnd('/');
        }

        // The same address that FakeMail() uses.
        return services.GetService<MailRecorder>() is not null
            ? "https://example.test"
            : throw new InvalidOperationException(
                "Links in emails need the app's address. Set Mail:BaseUrl in its configuration, such as to https://example.com.");
    }
}
