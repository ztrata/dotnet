using System.Text.Json;

namespace Ztrata.Authentication;

/// <summary>
/// Lets users sign in with a passkey instead of a password, and manages the ones they have. Creating or using a passkey takes two
/// requests: one for the options, and one with what the browser made of them. Both must come from the same browser.
/// </summary>
/// <typeparam name="TUser">The model of a user.</typeparam>
public interface IPasskeys<TUser>
    where TUser : class
{
    /// <summary>Starts adding a passkey. Its answer goes to <see cref="AddAsync"/>.</summary>
    Task<PasskeyOptions> GetCreationOptionsAsync(TUser user);

    /// <summary>
    /// Adds a passkey to a user. Only allow this after a recent login, with <see cref="RequireRecentLoginAttribute"/>. Whoever finds
    /// a browser that is signed in could otherwise add their own.
    /// </summary>
    /// <param name="credential">What <c>navigator.credentials.create()</c> returned, as JSON.</param>
    /// <param name="name">What the user calls the passkey.</param>
    Task<AuthResult> AddAsync(TUser user, JsonElement credential, string name);

    /// <summary>
    /// Starts signing in, or confirming a login. Its answer goes to <see cref="SignInAsync"/> or <see cref="ConfirmLoginAsync"/>.
    /// </summary>
    /// <param name="user">The user, if they are signed in. Otherwise, the browser asks which passkey to use.</param>
    Task<PasskeyOptions> GetRequestOptionsAsync(TUser? user = null);

    /// <summary>Signs in the user that a passkey belongs to.</summary>
    /// <param name="credential">What <c>navigator.credentials.get()</c> returned, as JSON.</param>
    /// <param name="remember">Whether the user stays signed in after closing the browser.</param>
    Task<AuthResult> SignInAsync(JsonElement credential, bool remember = false);

    /// <summary>
    /// Checks that it is still the user who is signed in, for routes with <see cref="RequireRecentLoginAttribute"/>. With a password,
    /// use <see cref="IAuthenticator{TUser}.ConfirmLoginAsync"/>.
    /// </summary>
    /// <param name="credential">What <c>navigator.credentials.get()</c> returned, as JSON.</param>
    Task<AuthResult> ConfirmLoginAsync(TUser user, JsonElement credential);

    /// <summary>Lists a user's passkeys, from old to new.</summary>
    Task<IReadOnlyList<PasskeyDetails>> ListAsync(TUser user);

    /// <summary>Renames one of a user's passkeys.</summary>
    Task<AuthResult> RenameAsync(TUser user, int id, string name);

    /// <summary>
    /// Removes one of a user's passkeys. This fails if it is their only way to sign in. If the user has no such passkey, there is
    /// nothing to do.
    /// </summary>
    Task<AuthResult> RemoveAsync(TUser user, int id);
}
