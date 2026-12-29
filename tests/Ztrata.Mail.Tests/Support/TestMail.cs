namespace Ztrata.Mail.Tests;

public sealed class TestMail(Action<MailBuilder> build) : Mailable
{
    /// <summary>An email with everything it needs, apart from a sender.</summary>
    public static TestMail Simple { get; } = new(static mail => mail.To("ada@example.com", "Ada").Subject("Secret subject").Text("Secret text"));

    protected override void Build(MailBuilder mail) => build(mail);
}
