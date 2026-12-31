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
    /// Signs a user in if the password is right. If it isn't, the result doesn't say whether there is such a user, or whether
    /// the account is locked.
    /// </summary>
    /// <param name="remember">Whether the user stays signed in after closing the browser.</param>
    Task<AuthResult> SignInAsync(string email, string password, bool remember = false);

    /// <summary>Signs a user in without a password, such as after they have registered.</summary>
    /// <param name="remember">Whether the user stays signed in after closing the browser.</param>
    Task SignInAsync(TUser user, bool remember = false);

    /// <summary>Signs the user out in this browser.</summary>
    Task SignOutAsync();

    /// <summary>Changes a user's password, and signs them out everywhere but in this browser.</summary>
    Task<AuthResult> ChangePasswordAsync(TUser user, string currentPassword, string newPassword);
}
