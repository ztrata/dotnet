using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Ztrata.Data;
using Ztrata.Queues;

namespace Ztrata.Authentication;

internal sealed class AccountLinks<TUser>(
    UserManager<TUser> users,
    IAuthenticator<TUser> authenticator,
    IUniqueEmails<TUser> emails,
    IdentityErrorDescriber errors,
    LinkSender<TUser> sender,
    LinkTokens tokens,
    AccountMails<TUser> mails,
    AttemptLimiter limiter,
    IQueue queue,
    IHttpContextAccessor accessor,
    IServiceProvider services) : IAccountLinks<TUser>
    where TUser : class
{
    public async Task<AuthResult> SendPasswordResetAsync(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        sender.ThrowIfNotReady();
        if (!TryStartEmail(email))
        {
            return AuthResult.TooManyEmails;
        }

        // Everything that depends on whether there is such a user happens in the job. Longer emails can't have one.
        if (email.Length <= 256)
        {
            await queue.EnqueueAsync(new SendPasswordReset(email));
        }

        return AuthResult.Success;
    }

    public async Task<AuthResult> ResetPasswordAsync(string token, string newPassword)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(newPassword);
        return await UseAsync(LinkPurpose.ResetPassword, token, async (user, link) =>
        {
            // The stamp changes with the password, so this is also what makes a link work only once.
            if (!await users.IsEmailConfirmedAsync(user)
                || await users.GetSecurityStampAsync(user) != link.Stamp
                || await users.GetEmailAsync(user) != link.Email)
            {
                return null;
            }

            // Ours has been checked. Identity only changes the password with a token of its own.
            return await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), newPassword);
        });
    }

    public async Task<AuthResult> SendEmailConfirmationAsync(TUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        sender.ThrowIfNotReady();
        if (await users.IsEmailConfirmedAsync(user))
        {
            return AuthResult.Success;
        }

        var email = (await users.GetEmailAsync(user))!;
        if (!TryStartEmail(email))
        {
            return AuthResult.TooManyEmails;
        }

        await queue.EnqueueAsync(new SendEmailConfirmation(await users.GetUserIdAsync(user), email, Stamp: null));
        return AuthResult.Success;
    }

    public async Task<AuthResult> SendEmailChangeAsync(TUser user, string newEmail, string currentPassword)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(newEmail);
        ArgumentNullException.ThrowIfNull(currentPassword);

        // Whoever finds a browser that is signed in could otherwise take over the account, or keep guessing.
        var email = (await users.GetEmailAsync(user))!;
        var address = accessor.HttpContext?.Connection.RemoteIpAddress;
        var normalizedEmail = users.NormalizeEmail(email);
        if (!limiter.TryStart(address, normalizedEmail))
        {
            return AuthResult.RateLimited("CurrentPassword");
        }

        if (!await users.CheckPasswordAsync(user, currentPassword))
        {
            return Fail(errors.PasswordMismatch());
        }

        if (email == newEmail)
        {
            return AuthResult.Success;
        }

        sender.ThrowIfNotReady();
        if (!EmailFormat.IsValid(newEmail))
        {
            return Fail(errors.InvalidEmail(newEmail));
        }

        var normalizedNewEmail = users.NormalizeEmail(newEmail);
        if (await emails.IsTakenAsync(user, normalizedNewEmail, CancellationToken.None))
        {
            return Fail(errors.DuplicateEmail(newEmail));
        }

        // Both addresses get an email, and the new one may be a stranger's.
        if (!limiter.TryStartEmail(address: null, normalizedEmail) || !limiter.TryStartEmail(address: null, normalizedNewEmail))
        {
            return AuthResult.TooManyEmails;
        }

        // On its own, so that an old address that no longer exists doesn't hold up the link. It has no link, so the queue may store it.
        await sender.GetMailer().QueueAsync(mails.EmailChanging(user, email, newEmail));
        await queue.EnqueueAsync(new SendEmailConfirmation(
            await users.GetUserIdAsync(user), newEmail, await users.GetSecurityStampAsync(user)));
        return AuthResult.Success;
    }

    public async Task<AuthResult> ConfirmEmailAsync(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return await UseAsync(LinkPurpose.ConfirmEmail, token, async (user, link) =>
        {
            if (await users.GetEmailAsync(user) == link.Email)
            {
                // Links are sometimes opened twice, such as by a mail server that checks them.
                if (await users.IsEmailConfirmedAsync(user))
                {
                    return IdentityResult.Success;
                }

                return await users.ConfirmEmailAsync(user, await users.GenerateEmailConfirmationTokenAsync(user));
            }

            if (link.Stamp is null || await users.GetSecurityStampAsync(user) != link.Stamp)
            {
                return null;
            }

            var result = await users.ChangeEmailAsync(user, link.Email, await users.GenerateChangeEmailTokenAsync(user, link.Email));
            if (result.Succeeded && accessor.HttpContext is { } context)
            {
                await AuthCookie.RefreshAsync(context, users, authenticator, user);
            }

            return result;
        });
    }

    private static AuthResult Fail(IdentityError error) => AuthResult.From(IdentityResult.Failed(error), "NewPassword");

    private bool TryStartEmail(string email) =>
        limiter.TryStartEmail(accessor.HttpContext?.Connection.RemoteIpAddress, users.NormalizeEmail(email));

    /// <param name="use">Returns null if the link no longer works for this user.</param>
    private async Task<AuthResult> UseAsync(LinkPurpose purpose, string token, Func<TUser, LinkToken, Task<IdentityResult?>> use)
    {
        if (tokens.Read(purpose, token) is not { } link || await users.FindByIdAsync(link.UserId) is not { } user)
        {
            return AuthResult.InvalidLink;
        }

        var entry = ModelSources.GetContext(services, typeof(TUser)).Entry(user);
        for (var attempt = 1; ; attempt++)
        {
            var result = await use(user, link);
            if (result is null)
            {
                return AuthResult.InvalidLink;
            }

            if (result.Succeeded)
            {
                return AuthResult.Success;
            }

            // The change that failed must not be saved later in this request.
            await entry.ReloadAsync();
            if (result.Errors.All(error => error.Code != nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                return AuthResult.From(result, "NewPassword");
            }

            // Something else has changed the user, such as the same link at the same time. Check again whether it still works.
            if (attempt == 5 || await users.FindByIdAsync(link.UserId) is not { } current || !ReferenceEquals(current, user))
            {
                return AuthResult.InvalidLink;
            }
        }
    }
}
