using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Authentication;

/// <summary>What a challenge is for. One can't be used for the other.</summary>
internal enum PasskeyPurpose
{
    Create,
    Request,
}

/// <summary>
/// Remembers what a browser was asked to sign, in an encrypted cookie. The answer only counts in the same browser, and for a few minutes.
/// </summary>
internal sealed class PasskeyChallenges(
    IDataProtectionProvider protection, IOptions<IdentityPasskeyOptions> options, IHostEnvironment environment, TimeProvider clock)
{
    public void Write(HttpContext context, PasskeyPurpose purpose, string? state)
    {
        var lastsFor = options.Value.AuthenticatorTimeout;
        var challenge = JsonSerializer.Serialize(new Challenge(state, clock.GetUtcNow() + lastsFor));
        context.Response.Cookies.Append(GetName(purpose), GetProtector(purpose).Protect(challenge), CreateCookie(context, lastsFor));
    }

    /// <summary>Returns null if there is no challenge, or if it has expired. The browser forgets it either way.</summary>
    public string? Take(HttpContext context, PasskeyPurpose purpose)
    {
        if (context.Request.Cookies[GetName(purpose)] is not { Length: > 0 } cookie)
        {
            return null;
        }

        context.Response.Cookies.Delete(GetName(purpose), CreateCookie(context, lastsFor: null));
        try
        {
            var challenge = JsonSerializer.Deserialize<Challenge>(GetProtector(purpose).Unprotect(cookie));
            return challenge?.Expires > clock.GetUtcNow() ? challenge.State : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static string GetName(PasskeyPurpose purpose) => $".Ztrata.Passkey.{purpose}";

    private IDataProtector GetProtector(PasskeyPurpose purpose) =>
        protection.CreateProtector("Ztrata.Authentication.Passkeys", purpose.ToString());

    private CookieOptions CreateCookie(HttpContext context, TimeSpan? lastsFor) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        MaxAge = lastsFor,
        Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/",
        SameSite = SameSiteMode.Strict,

        // The same as for the cookie that keeps users signed in.
        Secure = !environment.IsDevelopment() || context.Request.IsHttps,
    };

    private sealed record Challenge(string? State, DateTimeOffset Expires);
}
