using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Ztrata.Authentication;

/// <summary>Identity checks the passkeys. This keeps the challenges, and decides what a passkey may be used for.</summary>
internal sealed partial class Passkeys<TUser, TKey>(
    UserManager<TUser> users,
    UserStore<TUser, TKey> store,
    IPasskeyHandler<TUser> handler,
    PasskeyChallenges challenges,
    IAuthenticator<TUser> authenticator,
    AttemptLimiter limiter,
    IHttpContextAccessor accessor,
    TimeProvider clock,
    ILogger<Passkeys<TUser, TKey>> logger) : IPasskeys<TUser>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    private HttpContext Context => accessor.HttpContext
        ?? throw new InvalidOperationException("Passkeys can only be added or used during a request, as that takes a cookie.");

    public async Task<PasskeyOptions> GetCreationOptionsAsync(TUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        var entity = new PasskeyUserEntity { Id = await users.GetUserIdAsync(user), Name = user.Email, DisplayName = user.Email };
        var options = await handler.MakeCreationOptionsAsync(entity, Context);
        challenges.Write(Context, PasskeyPurpose.Create, options.AttestationState);
        return new(options.CreationOptionsJson);
    }

    public async Task<AuthResult> AddAsync(TUser user, JsonElement credential, string name)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(name);
        if (CheckName(ref name) is { } invalid)
        {
            return invalid;
        }

        if (challenges.Take(Context, PasskeyPurpose.Create) is not { } state)
        {
            return AuthResult.PasskeyNotAdded;
        }

        var result = await handler.PerformAttestationAsync(new()
        {
            HttpContext = Context,
            CredentialJson = GetJson(credential),
            AttestationState = state,
        });
        if (!result.Succeeded)
        {
            LogNotAdded(result.Failure.Message);
            return AuthResult.PasskeyNotAdded;
        }

        // Someone else may have signed in to this browser since it was asked.
        if (result.UserEntity.Id != await users.GetUserIdAsync(user))
        {
            return AuthResult.PasskeyNotAdded;
        }

        result.Passkey.Name = name;
        return AuthResult.From(await users.AddOrUpdatePasskeyAsync(user, result.Passkey), "");
    }

    public async Task<PasskeyOptions> GetRequestOptionsAsync(TUser? user = null)
    {
        var options = await handler.MakeRequestOptionsAsync(user, Context);
        challenges.Write(Context, PasskeyPurpose.Request, options.AssertionState);
        return new(options.RequestOptionsJson);
    }

    public async Task<AuthResult> SignInAsync(JsonElement credential, bool remember = false)
    {
        if (!limiter.TryStart(Context.Connection.RemoteIpAddress))
        {
            return AuthResult.RateLimited("Passkey");
        }

        if (await CheckAsync(credential, expected: null) is not { } user)
        {
            return AuthResult.WrongPasskey;
        }

        await authenticator.SignInAsync(user, remember);
        return AuthResult.Success;
    }

    public async Task<AuthResult> ConfirmLoginAsync(TUser user, JsonElement credential)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!limiter.TryStart(Context.Connection.RemoteIpAddress))
        {
            return AuthResult.RateLimited("Passkey");
        }

        if (await CheckAsync(credential, user) is null)
        {
            return AuthResult.WrongPasskey;
        }

        await AuthCookie.RefreshAsync(Context, users, user, isRecentLogin: true);
        return AuthResult.Success;
    }

    public async Task<IReadOnlyList<PasskeyDetails>> ListAsync(TUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return [.. (await store.ListPasskeysAsync(user, Context.RequestAborted)).Select(static passkey =>
            new PasskeyDetails(passkey.Id, passkey.Name, new(passkey.CreatedAt, TimeSpan.Zero), passkey.LastUsedAt))];
    }

    public async Task<AuthResult> RenameAsync(TUser user, int id, string name)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(name);
        if (CheckName(ref name) is { } invalid)
        {
            return invalid;
        }

        var passkeys = await store.ListPasskeysAsync(user, Context.RequestAborted);
        if (passkeys.FirstOrDefault(passkey => passkey.Id == id) is not { } passkey)
        {
            return AuthResult.Fail("Name", "This passkey no longer exists.");
        }

        passkey.Name = name;
        return AuthResult.From(await users.UpdateAsync(user), "");
    }

    public async Task<AuthResult> RemoveAsync(TUser user, int id)
    {
        ArgumentNullException.ThrowIfNull(user);
        var passkeys = await store.ListPasskeysAsync(user, Context.RequestAborted);
        if (passkeys.FirstOrDefault(passkey => passkey.Id == id) is not { } passkey)
        {
            return AuthResult.Success;
        }

        if (passkeys.Count == 1 && !await users.HasPasswordAsync(user))
        {
            return AuthResult.Fail("Passkey", "This is your only way to sign in. Add another passkey or a password first.");
        }

        // This also saves the user, which fails if they were changed since. Two requests at once can't remove the last two.
        return AuthResult.From(await users.RemovePasskeyAsync(user, passkey.CredentialId), "");
    }

    /// <summary>Returns who a passkey belongs to, or null if it can't be used.</summary>
    private async Task<TUser?> CheckAsync(JsonElement credential, TUser? expected)
    {
        if (challenges.Take(Context, PasskeyPurpose.Request) is not { } state)
        {
            return null;
        }

        var result = await handler.PerformAssertionAsync(new()
        {
            HttpContext = Context,
            CredentialJson = GetJson(credential),
            AssertionState = state,
        });
        if (!result.Succeeded)
        {
            LogRefused(result.Failure.Message);
            return null;
        }

        var user = result.User;
        if (expected is not null && !user.Id.Equals(expected.Id))
        {
            return null;
        }

        // An account can also be locked by an admin, so a passkey doesn't get around it.
        if (await users.IsLockedOutAsync(user))
        {
            return null;
        }

        await store.SetPasskeyUsedAsync(user, result.Passkey.CredentialId, clock.GetUtcNow(), Context.RequestAborted);
        return (await users.AddOrUpdatePasskeyAsync(user, result.Passkey)).Succeeded ? user : null;
    }

    private static AuthResult? CheckName(ref string name)
    {
        name = name.Trim();
        return name.Length switch
        {
            0 => AuthResult.Fail("Name", "Give the passkey a name."),
            > Passkey<TUser, TKey>.MaxNameLength =>
                AuthResult.Fail("Name", $"The name can't be longer than {Passkey<TUser, TKey>.MaxNameLength} characters."),
            _ => null,
        };
    }

    /// <summary>A body without a credential leaves it undefined, which has no text.</summary>
    private static string GetJson(JsonElement credential) =>
        credential.ValueKind == JsonValueKind.Undefined ? "null" : credential.GetRawText();

    [LoggerMessage(LogLevel.Debug, "A passkey was not added: {Reason}")]
    private partial void LogNotAdded(string reason);

    [LoggerMessage(LogLevel.Debug, "A passkey was refused: {Reason}")]
    private partial void LogRefused(string reason);
}
