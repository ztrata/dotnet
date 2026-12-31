using Ztrata.Mail;

namespace Ztrata.Authentication;

/// <summary>
/// The emails about a user's account. To replace some of them, inherit from this and mark the derived class with
/// <c>[Scoped(BaseType = typeof(AccountMails&lt;User&gt;))]</c>, or register it as a scoped <c>AccountMails&lt;User&gt;</c> after <c>AddZtrata</c>.
/// </summary>
/// <typeparam name="TUser">The model of a user.</typeparam>
public class AccountMails<TUser>
    where TUser : class
{
    /// <summary>The email with the link to reset a password.</summary>
    public virtual Mailable ResetPassword(TUser user, AccountLink link) => new ResetPasswordMail(link);

    /// <summary>The email with the link to confirm an email. Send it to the link's address, as the user may still have an old one.</summary>
    public virtual Mailable ConfirmEmail(TUser user, AccountLink link) => new ConfirmEmailMail(link);

    /// <summary>Tells the user's current address that they asked for a new one. Send it to <paramref name="currentEmail"/>.</summary>
    public virtual Mailable EmailChanging(TUser user, string currentEmail, string newEmail) => new EmailChangingMail(currentEmail, newEmail);
}
