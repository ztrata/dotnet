namespace Ztrata.Mail.Tests;

public sealed class MailBuilderTests
{
    private static readonly MailAddress Sender = new("shop@example.com", "Shop");

    [Fact]
    public void Default_Sender_Can_Be_Overridden()
    {
        Assert.Same(Sender, TestMail.Simple.Write().ToMessage(Sender).From);

        var message = new TestMail(static mail => mail.From("sales@example.org").To("ada@example.com").Text("Hi")).Write().ToMessage(Sender);
        Assert.Equal("sales@example.org", message.From.Email);
        Assert.EndsWith("@example.org", message.Id);
    }

    [Fact]
    public void Missing_Parts_Are_Clear_Errors()
    {
        AssertError("TestMail has no sender", static mail => mail.To("ada@example.com").Text("Hi"), sender: null);
        AssertError("TestMail has no recipient", static mail => mail.Text("Hi"), Sender);
        AssertError("TestMail has no content", static mail => mail.To("ada@example.com").Text(" "), Sender);

        static void AssertError(string expected, Action<MailBuilder> build, MailAddress? sender) =>
            Assert.StartsWith(expected, Assert.Throws<InvalidOperationException>(() => new TestMail(build).Write().ToMessage(sender)).Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ada")]
    [InlineData("ada@")]
    [InlineData("ada@example.com,eve@example.com")]
    [InlineData("ada@example.com\r\nBcc: eve@example.com")]
    [InlineData("Ada <ada@example.com>")]
    [InlineData(" ada@example.com")]
    public void Invalid_Addresses_Are_Refused_Without_Repeating_Them(string email)
    {
        var exception = Assert.Throws<ArgumentException>(() => new MailAddress(email));
        Assert.StartsWith("This is not a valid email address.", exception.Message);
        Assert.DoesNotContain("eve", exception.Message);
    }

    [Theory]
    [InlineData("ada+shop@mail.example.com")]
    [InlineData("ada@bücher.example")]
    [InlineData("ada@xn--bcher-kva.example")]
    [InlineData("o'brien@example.com")]
    public void Valid_Addresses_Are_Kept_As_They_Are(string email) => Assert.Equal(email, new MailAddress(email).Email);

    [Fact]
    public void Line_Breaks_Are_Removed_From_Names_And_Subjects()
    {
        var message = new TestMail(static mail => mail
            .To("ada@example.com", "Ada\r\nBcc: eve@example.com")
            .Subject("Welcome\nX-Header: 1")
            .Attach("a\r\nb.txt", [])).Write().ToMessage(Sender);

        Assert.Equal("Ada  Bcc: eve@example.com", message.To[0].Name);
        Assert.Equal("Welcome X-Header: 1", message.Subject);
        Assert.Equal("a  b.txt", message.Attachments[0].Name);
    }

    [Fact]
    public void Attachments_Get_Their_Type_From_Their_Name()
    {
        var message = new TestMail(static mail => mail
            .To("ada@example.com").Attach("invoice.pdf", [1]).Attach("data", [2], "text/csv")).Write().ToMessage(Sender);

        Assert.Equal(["application/pdf", "text/csv"], message.Attachments.Select(static file => file.ContentType));
        Assert.Throws<ArgumentException>(static () =>
            new TestMail(static mail => mail.To("ada@example.com").Attach("a", [], "nonsense")).Write().ToMessage(Sender));
    }
}
