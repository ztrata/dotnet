namespace Ztrata.Authentication;

/// <summary>
/// Registers users, and signs them in and out. To reset passwords and confirm emails, use <see cref="IAccountLinks{TUser}"/>. For
/// anything else, use Identity's <c>UserManager</c>.
/// </summary>
/// <typeparam name="TUser">The model of a user.</typeparam>
public interface IAuthenticator<TUser>
    where TUser : class
{
    /// <summary>Saves a new user, without signing them in. This also works outside of a request, such as in a seeder.</summary>
    Task<AuthResult> RegisterAsync(TUser user, string password);

    /// <summary>
    /// Verifies a password and either signs the user in or returns <see cref="AuthResult.RequiresTwoFactor"/>.
    /// An incorrect password, unknown user and locked account give the same result.
    /// </summary>
    /// <param name="remember">Whether the user stays signed in after closing the browser.</param>
    Task<AuthResult> SignInAsync(string email, string password, bool remember = false);

    /// <summary>Whether this browser has a pending two-factor sign-in.</summary>
    Task<bool> HasPendingTwoFactorAsync();

    /// <summary>Completes a pending sign-in. Returns null if the browser must start again with its password.</summary>
    Task<AuthResult?> CompleteTwoFactorAsync(string? code, string? recoveryCode);

    /// <summary>Signs a user in without a password, such as after they have registered.</summary>
    /// <param name="remember">Whether the user stays signed in after closing the browser.</param>
    Task SignInAsync(TUser user, bool remember = false);

    /// <summary>Signs the user out in this browser.</summary>
    Task SignOutAsync();

    /// <summary>Changes a user's password, and signs them out everywhere but in this browser.</summary>
    Task<AuthResult> ChangePasswordAsync(TUser user, string currentPassword, string newPassword);

    /// <summary>
    /// Checks the password of the user who is signed in once more, for routes with <see cref="RequireRecentLoginAttribute"/>. Wrong
    /// ones count towards locking the account.
    /// </summary>
    Task<AuthResult> ConfirmLoginAsync(TUser user, string password);
}
