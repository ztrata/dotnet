namespace Ztrata.Mail;

/// <summary>An email. Its constructor takes the data, and <see cref="Build"/> writes the email.</summary>
public abstract class Mailable
{
    /// <summary>Says who the email is for, and what is in it.</summary>
    protected abstract void Build(MailBuilder mail);

    internal MailBuilder Write()
    {
        var builder = new MailBuilder(GetType().Name);
        Build(builder);
        return builder;
    }
}
