namespace Ztrata.Authentication;

/// <summary>
/// Emails users links to reset their password or confirm their email, and handles those links. The app needs <c>UseMail()</c>, with a
/// <c>BaseUrl</c> that the links start with.
/// </summary>
/// <typeparam name="TUser">The model of a user.</typeparam>
public interface IAccountLinks<TUser>
    where TUser : class
{
    /// <summary>
    /// Emails a link to <see cref="AuthOptions.ResetPasswordPath"/> for a confirmed email. Show the same message whether or not
    /// a link can be sent.
    /// </summary>
    Task<AuthResult> SendPasswordResetAsync(string email);

    /// <summary>Changes the password of the user who got the link, and signs them out everywhere. A link only works once.</summary>
    /// <param name="token">The <c>token</c> in the link's query.</param>
    Task<AuthResult> ResetPasswordAsync(string token, string newPassword);

    /// <summary>
    /// Emails a link to <see cref="AuthOptions.ConfirmEmailPath"/>, such as after the user has registered. Does nothing if the
    /// email is already confirmed.
    /// </summary>
    Task<AuthResult> SendEmailConfirmationAsync(TUser user);

    /// <summary>
    /// Emails a link to a new address, and tells the old one. The user keeps the old email until the link is used. Changing or
    /// resetting the password cancels the link. Submitting the current address succeeds without sending email.
    /// </summary>
    Task<AuthResult> SendEmailChangeAsync(TUser user, string newEmail, string currentPassword);

    /// <summary>
    /// Confirms the email that the link was sent to. If it is a new one, it replaces the old one, and the user is signed out
    /// everywhere but in this browser.
    /// </summary>
    /// <param name="token">The <c>token</c> in the link's query.</param>
    Task<AuthResult> ConfirmEmailAsync(string token);
}
