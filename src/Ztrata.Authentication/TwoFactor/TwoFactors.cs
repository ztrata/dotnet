using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ztrata.Authentication;

internal sealed class TwoFactors<TUser, TKey>(
    UserManager<TUser> users,
    UserStore<TUser, TKey> store,
    IDataProtectionProvider protection,
    IHttpContextAccessor accessor,
    AttemptLimiter limiter) : ITwoFactors<TUser>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    internal const string Scheme = "Ztrata.TwoFactor";
    private const string VersionClaim = "ztrata.factor-version";
    private const string RememberProperty = "ztrata.remember";
    private static readonly AuthResult Conflict = AuthResult.Fail("TwoFactor", "Two-factor settings changed. Try again.");
    private readonly IDataProtector _recoveryCodes = protection.CreateProtector(
        "Ztrata.Authentication.RecoveryCodes", typeof(TUser).FullName!);

    public async Task<bool> IsEnabledAsync(TUser user) => await store.FindTwoFactorAsync(user) is { Enabled: true };

    public async Task<AuthResult> BeginSetupAsync(TUser user)
    {
        if (await store.FindTwoFactorAsync(user) is not null)
        {
            return AuthResult.Success;
        }

        await store.SetAuthenticatorKeyAsync(user, users.GenerateNewAuthenticatorKey(), default);
        try
        {
            return await SaveAsync(user);
        }
        catch (DbUpdateException exception) when (exception.Entries.Any(entry => entry.Entity is TwoFactor<TUser, TKey>))
        {
            // A second setup request may have created the row while this one was preparing it.
            return Conflict;
        }
    }

    public async Task<string?> GetSetupKeyAsync(TUser user) =>
        await store.FindTwoFactorAsync(user) is { Enabled: false } ? await users.GetAuthenticatorKeyAsync(user) : null;

    public async Task<AuthResult> ConfirmAsync(TUser user, string code)
    {
        if (!limiter.TryStart(accessor.HttpContext?.Connection.RemoteIpAddress, user.NormalizedEmail))
        {
            return AuthResult.RateLimited("Code");
        }

        if (await store.FindTwoFactorAsync(user) is not { Enabled: false } factor)
        {
            return Conflict;
        }

        if (!await VerifyCodeAsync(user, code))
        {
            return AuthResult.Fail("Code", "Enter a valid code from your authenticator app.");
        }

        factor.ProtectedRecoveryCodes = NewRecoveryCodes();
        factor.Enabled = true;
        factor.Version = Guid.NewGuid();
        return await UpdateSecurityStampAsync(user);
    }

    public async Task<AuthResult> DisableAsync(TUser user)
    {
        if (await store.FindTwoFactorAsync(user) is not { } factor)
        {
            return AuthResult.Success;
        }

        store.RemoveTwoFactor(factor);
        return await UpdateSecurityStampAsync(user);
    }

    public async Task<string[]?> GetRecoveryCodesAsync(TUser user) =>
        await store.FindTwoFactorAsync(user) is { Enabled: true } factor ? ReadRecoveryCodes(factor) : null;

    public async Task<AuthResult> RegenerateRecoveryCodesAsync(TUser user)
    {
        if (await store.FindTwoFactorAsync(user) is not { Enabled: true } factor)
        {
            return Conflict;
        }

        factor.ProtectedRecoveryCodes = NewRecoveryCodes();
        factor.Version = Guid.NewGuid();
        return await SaveAsync(user);
    }

    internal async Task<bool> StartChallengeAsync(HttpContext context, TUser user, bool remember)
    {
        if (await store.FindTwoFactorAsync(user) is not { Enabled: true } factor)
        {
            return false;
        }

        var identity = new ClaimsIdentity(
        [
            new(ClaimTypes.NameIdentifier, await users.GetUserIdAsync(user)),
            new(VersionClaim, factor.Version.ToString("N")),
            new(users.Options.ClaimsIdentity.SecurityStampClaimType, user.SecurityStamp),
        ], Scheme);
        var properties = new AuthenticationProperties();
        properties.SetString(RememberProperty, remember ? "true" : "false");
        await context.SignInAsync(Scheme, new ClaimsPrincipal(identity), properties);
        return true;
    }

    internal async Task<(TUser User, TwoFactor<TUser, TKey> Factor, bool Remember)?> ReadChallengeAsync(HttpContext context)
    {
        var ticket = await context.AuthenticateAsync(Scheme);
        if (!ticket.Succeeded || ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier) is not { } id
            || await users.FindByIdAsync(id) is not { } user
            || ticket.Principal.FindFirstValue(users.Options.ClaimsIdentity.SecurityStampClaimType) != user.SecurityStamp
            || await store.FindTwoFactorAsync(user) is not { Enabled: true } factor
            || ticket.Principal.FindFirstValue(VersionClaim) != factor.Version.ToString("N")
            || await users.IsLockedOutAsync(user))
        {
            return null;
        }

        return (user, factor, ticket.Properties.GetString(RememberProperty) == "true");
    }

    internal Task<bool> VerifyCodeAsync(TUser user, string code) =>
        code.Length == 6 && code.All(char.IsAsciiDigit)
            ? users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code)
            : Task.FromResult(false);

    internal bool RedeemRecoveryCode(TwoFactor<TUser, TKey> factor, string code)
    {
        var provided = Encoding.ASCII.GetBytes(code.Trim().ToUpperInvariant());
        var codes = ReadRecoveryCodes(factor);
        var remaining = codes.Where(candidate => !CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(candidate), provided)).ToArray();
        if (remaining.Length == codes.Length)
        {
            return false;
        }

        factor.ProtectedRecoveryCodes = _recoveryCodes.Protect(string.Join(';', remaining));
        return true;
    }

    private string NewRecoveryCodes() => _recoveryCodes.Protect(string.Join(';', Enumerable.Range(0, 8)
        .Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(8)))));

    private string[] ReadRecoveryCodes(TwoFactor<TUser, TKey> factor) =>
        factor.ProtectedRecoveryCodes is { } codes
            ? _recoveryCodes.Unprotect(codes).Split(';', StringSplitOptions.RemoveEmptyEntries)
            : [];

    private async Task<AuthResult> SaveAsync(TUser user) => (await users.UpdateAsync(user)).Succeeded ? AuthResult.Success : Conflict;

    private async Task<AuthResult> UpdateSecurityStampAsync(TUser user)
    {
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
        {
            return Conflict;
        }

        if (accessor.HttpContext is { } context)
        {
            await AuthCookie.RefreshAsync(context, users, user, isRecentLogin: false);
        }

        return AuthResult.Success;
    }
}
