using Ztrata.Mail;

namespace Ztrata.Authentication;

/// <summary>The default email with a link to reset a password. Replace it with <see cref="AccountMails{TUser}"/>.</summary>
public sealed class ResetPasswordMail(AccountLink link) : Mailable
{
    public AccountLink Link => link;

    protected override void Build(MailBuilder mail) => mail.To(link.Email).Subject("Reset your password").View<ResetPasswordEmail>();
}

/// <summary>The default email with a link to confirm an email. Replace it with <see cref="AccountMails{TUser}"/>.</summary>
public sealed class ConfirmEmailMail(AccountLink link) : Mailable
{
    public AccountLink Link => link;

    protected override void Build(MailBuilder mail) => mail.To(link.Email).Subject("Confirm your email").View<ConfirmEmailEmail>();
}

/// <summary>The default email to a user's current address when they ask for a new one. Replace it with <see cref="AccountMails{TUser}"/>.</summary>
public sealed class EmailChangingMail(string currentEmail, string newEmail) : Mailable
{
    public string NewEmail => newEmail;

    protected override void Build(MailBuilder mail) => mail.To(currentEmail).Subject("Your email is about to change").View<EmailChangingEmail>();
}
