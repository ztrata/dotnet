using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Ztrata.Data;

namespace Ztrata.Authentication;

internal sealed partial class Authenticator<TUser, TKey>(
    UserManager<TUser> users,
    IHttpContextAccessor accessor,
    AttemptLimiter limiter,
    DecoyPassword<TUser> decoy,
    TimeProvider clock,
    IServiceProvider services,
    UserStore<TUser, TKey> store,
    TwoFactors<TUser, TKey> factors,
    ILogger<Authenticator<TUser, TKey>> logger) : IAuthenticator<TUser>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    private HttpContext Context => accessor.HttpContext
        ?? throw new InvalidOperationException("Users can only sign in or out during a request, as that sets a cookie.");

    public async Task<AuthResult> RegisterAsync(TUser user, string password)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(password);
        return AuthResult.From(await users.CreateAsync(user, password), "Password");
    }

    public async Task<AuthResult> SignInAsync(string email, string password, bool remember = false)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);
        if (!limiter.TryStart(Context.Connection.RemoteIpAddress, users.NormalizeEmail(email)))
        {
            return AuthResult.RateLimited("Email");
        }

        decoy.Prepare(users.PasswordHasher);
        var user = await users.FindByEmailAsync(email);
        if (user is null || await users.IsLockedOutAsync(user) || !await users.HasPasswordAsync(user))
        {
            decoy.Check(users.PasswordHasher, password);
            return AuthResult.WrongCredentials;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await CountFailureAsync(user);
            return AuthResult.WrongCredentials;
        }

        if (await factors.StartChallengeAsync(Context, user, remember))
        {
            return AuthResult.TwoFactorRequired;
        }

        if (await users.GetAccessFailedCountAsync(user) > 0)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        await SignInAsync(user, remember);
        return AuthResult.Success;
    }

    public async Task<bool> HasPendingTwoFactorAsync() => await factors.ReadChallengeAsync(Context) is not null;

    public async Task<AuthResult?> CompleteTwoFactorAsync(string? code, string? recoveryCode)
    {
        if (await factors.ReadChallengeAsync(Context) is not { } pending)
        {
            await Context.SignOutAsync(TwoFactors<TUser, TKey>.Scheme);
            return null;
        }

        var useRecoveryCode = !string.IsNullOrWhiteSpace(recoveryCode);
        var field = useRecoveryCode ? "RecoveryCode" : "Code";
        var user = pending.User;
        if (!limiter.TryStart(Context.Connection.RemoteIpAddress, user.NormalizedEmail))
        {
            return AuthResult.RateLimited(field);
        }

        var verified = useRecoveryCode
            ? string.IsNullOrWhiteSpace(code) && factors.RedeemRecoveryCode(pending.Factor, recoveryCode!)
            : await factors.VerifyCodeAsync(user, code?.Trim() ?? "");
        if (!verified)
        {
            await CountFailureAsync(user);
            return AuthResult.Fail(field, useRecoveryCode
                ? "This recovery code didn't work. Check the code or try another one."
                : "Enter a valid code from your authenticator app.");
        }

        // Changing the factor version consumes the pending ticket. Save it and any redeemed code
        // together with the user's lockout state before issuing the application cookie.
        pending.Factor.Version = Guid.NewGuid();
        await store.ResetAccessFailedCountAsync(user, Context.RequestAborted);
        if (!(await users.UpdateAsync(user)).Succeeded)
        {
            return AuthResult.Fail(field, "This sign-in couldn't be completed. Try again.");
        }

        await Context.SignOutAsync(TwoFactors<TUser, TKey>.Scheme);
        await SignInAsync(user, pending.Remember);
        return AuthResult.Success;
    }

    public Task SignInAsync(TUser user, bool remember = false)
    {
        ArgumentNullException.ThrowIfNull(user);
        return AuthCookie.SignInAsync(Context, user, AuthCookie.CreateProperties(remember, clock));
    }

    public async Task SignOutAsync()
    {
        await Context.SignOutAsync(AuthCookie.Scheme);
        if ((await Context.AuthenticateAsync(TwoFactors<TUser, TKey>.Scheme)).Succeeded)
        {
            await Context.SignOutAsync(TwoFactors<TUser, TKey>.Scheme);
        }

        // For the rest of this request.
        Context.User = new ClaimsPrincipal(new ClaimsIdentity());
    }

    public async Task<AuthResult> ChangePasswordAsync(TUser user, string currentPassword, string newPassword)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(currentPassword);
        ArgumentNullException.ThrowIfNull(newPassword);

        // Whoever finds a browser that is signed in could otherwise keep guessing.
        if (!limiter.TryStart(address: null, users.NormalizeEmail(await users.GetEmailAsync(user))))
        {
            return AuthResult.RateLimited("CurrentPassword");
        }

        var result = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded && accessor.HttpContext is { } context)
        {
            await AuthCookie.RefreshAsync(context, users, user, isRecentLogin: true);
        }

        return AuthResult.From(result, "NewPassword");
    }

    public async Task<AuthResult> ConfirmLoginAsync(TUser user, string password)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(password);
        if (!limiter.TryStart(Context.Connection.RemoteIpAddress, users.NormalizeEmail(await users.GetEmailAsync(user))))
        {
            return AuthResult.RateLimited("Password");
        }

        if (await users.IsLockedOutAsync(user))
        {
            return AuthResult.WrongPassword;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await CountFailureAsync(user);
            return AuthResult.WrongPassword;
        }

        if (await users.GetAccessFailedCountAsync(user) > 0)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        await AuthCookie.RefreshAsync(Context, users, user, isRecentLogin: true);
        return AuthResult.Success;
    }

    /// <summary>Counts a failed credential check, and locks the account if there were too many.</summary>
    private async Task CountFailureAsync(TUser user)
    {
        // Count simultaneous failures even if another request updates the user first.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            if ((await users.AccessFailedAsync(user)).Succeeded)
            {
                if (await users.IsLockedOutAsync(user))
                {
                    LogLocked(await users.GetUserIdAsync(user));
                }

                return;
            }

            await ModelSources.GetContext(services, typeof(TUser)).Entry(user).ReloadAsync();
            if (await users.IsLockedOutAsync(user))
            {
                return;
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "The account of user {UserId} is temporarily locked after too many failed authentication attempts.")]
    private partial void LogLocked(string userId);
}
