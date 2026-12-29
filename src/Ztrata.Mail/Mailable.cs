namespace Ztrata.Mail;

/// <summary>An email. Its constructor takes the data, and <see cref="Build"/> writes the email.</summary>
public abstract class Mailable
{
    /// <summary>Says who the email is for, and what is in it.</summary>
    protected abstract void Build(MailBuilder mail);

    internal MailMessage ToMessage(MailAddress? defaultFrom)
    {
        var builder = new MailBuilder();
        Build(builder);
        return builder.ToMessage(GetType().Name, defaultFrom);
    }
}
