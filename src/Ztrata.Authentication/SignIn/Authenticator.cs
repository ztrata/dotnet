using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Ztrata.Data;

namespace Ztrata.Authentication;

internal sealed partial class Authenticator<TUser>(
    UserManager<TUser> users,
    IUserClaimsPrincipalFactory<TUser> principals,
    IHttpContextAccessor accessor,
    AttemptLimiter limiter,
    DecoyPassword<TUser> decoy,
    TimeProvider clock,
    IServiceProvider services,
    ILogger<Authenticator<TUser>> logger) : IAuthenticator<TUser>
    where TUser : class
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

        if (await users.GetAccessFailedCountAsync(user) > 0)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        await SignInAsync(user, remember);
        return AuthResult.Success;
    }

    public Task SignInAsync(TUser user, bool remember = false)
    {
        ArgumentNullException.ThrowIfNull(user);
        return SignInAsync(user, AuthCookie.CreateProperties(remember, clock));
    }

    public async Task SignOutAsync()
    {
        await Context.SignOutAsync(AuthCookie.Scheme);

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
            // The old cookie no longer works. The new one is remembered if that one was.
            var current = await context.AuthenticateAsync(AuthCookie.Scheme);
            if (current.Succeeded && users.GetUserId(current.Principal) == await users.GetUserIdAsync(user))
            {
                await SignInAsync(user, current.Properties.IsPersistent);
            }
        }

        return AuthResult.From(result, "NewPassword");
    }

    private async Task SignInAsync(TUser user, AuthenticationProperties properties)
    {
        var principal = await principals.CreateAsync(user);
        await Context.SignInAsync(AuthCookie.Scheme, principal, properties);
        Context.User = principal;
    }

    /// <summary>Counts a wrong password, and locks the account if there were too many.</summary>
    private async Task CountFailureAsync(TUser user)
    {
        // Someone who tries many passwords at once must not get away with only one of them being counted.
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

    [LoggerMessage(LogLevel.Warning, "The account of user {UserId} is locked for a while, after too many wrong passwords.")]
    private partial void LogLocked(string userId);
}
