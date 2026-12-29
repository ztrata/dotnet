using System.Diagnostics;
using System.Security.Authentication;
using System.Text;
using MimeKit;

namespace Ztrata.Mail.Tests;

public sealed class SmtpTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Whole_Email_Is_Sent()
    {
        await using var server = new SmtpServer();
        await using var app = CreateApp(server);
        await app.Mailer.SendAsync(
            new TestMail(static mail => mail
                .To("ada@example.com", "Ada Lovelace").To("bob@example.com")
                .Cc("carol@example.com").Bcc("dave@example.com").ReplyTo("help@example.com")
                .Subject("Olá").Text("Text ✓").Html("<p>HTML ✓</p>").Attach("a.bin", [1, 2, 3])),
            Token);

        Assert.Equal(
            ["ada@example.com", "bob@example.com", "carol@example.com", "dave@example.com"],
            server.Commands.Where(static c => c.StartsWith("RCPT")).Select(static c => c.Split('<', '>')[1]));

        var raw = Assert.Single(server.Emails);
        Assert.DoesNotContain("dave", raw);
        var email = MimeMessage.Load(new MemoryStream(Encoding.Latin1.GetBytes(raw)), Token);
        Assert.Equal("\"Shop\" <shop@example.com>", email.From.ToString());
        Assert.Equal("Ada Lovelace", email.To[0].Name);
        Assert.Equal("carol@example.com", email.Cc.ToString());
        Assert.Equal("help@example.com", email.ReplyTo.ToString());
        Assert.Equal("Olá", email.Subject);
        Assert.Equal("Text ✓", email.TextBody?.TrimEnd());
        Assert.Equal("<p>HTML ✓</p>", email.HtmlBody?.TrimEnd());
        Assert.EndsWith("@example.com", email.MessageId);

        var attachment = Assert.IsType<MimePart>(Assert.Single(email.Attachments));
        using var content = new MemoryStream();
        await attachment.Content!.DecodeToAsync(content, Token);
        Assert.Equal("a.bin", attachment.FileName);
        Assert.Equal([1, 2, 3], content.ToArray());
    }

    [Fact]
    public async Task Signs_In_With_The_Username_And_Password()
    {
        await using var server = new SmtpServer();
        await using var app = CreateApp(server, static smtp => (smtp.Username, smtp.Password) = ("user", "pass"));
        await app.Mailer.SendAsync(TestMail.Simple, Token);

        var auth = Assert.Single(server.Commands, static c => c.StartsWith("AUTH PLAIN "));
        Assert.Equal("\0user\0pass", Encoding.UTF8.GetString(Convert.FromBase64String(auth["AUTH PLAIN ".Length..])));
    }

    [Theory]
    [InlineData(SmtpSecurity.Auto)]
    [InlineData(SmtpSecurity.StartTls)]
    public async Task Nothing_Private_Is_Sent_If_The_Server_Has_No_Encryption(SmtpSecurity security)
    {
        await using var server = new SmtpServer();
        await using var app = CreateApp(server, smtp => (smtp.Security, smtp.Username, smtp.Password) = (security, "user", "pass"));

        await Assert.ThrowsAsync<NotSupportedException>(() => app.Mailer.SendAsync(TestMail.Simple, Token));
        Assert.DoesNotContain(server.Commands, static c => c.StartsWith("AUTH") || c.StartsWith("MAIL"));
    }

    [Fact]
    public async Task Tls_Encrypts_The_Connection_From_The_Start()
    {
        await using var server = new SmtpServer { IsSilent = true };
        await using var app = CreateApp(server, static smtp => (smtp.Security, smtp.Timeout) = (SmtpSecurity.Tls, TimeSpan.FromSeconds(1)));

        await Assert.ThrowsAnyAsync<Exception>(() => app.Mailer.SendAsync(TestMail.Simple, Token));
        Assert.True(server.Commands.TryPeek(out var first));
        Assert.Equal('\x16', first[0]); // The first byte of a TLS handshake.
    }

    [Theory]
    [InlineData(550, true)]
    [InlineData(451, false)]
    public async Task Refused_Emails_Say_Why_Without_Addresses(int status, bool isPermanent)
    {
        await using var server = new SmtpServer { Responses = { ["RCPT"] = $"{status} <ada@example.com> refused" } };
        await using var app = CreateApp(server);

        var exception = await Assert.ThrowsAsync<MailRefusedException>(() => app.Mailer.SendAsync(TestMail.Simple, Token));
        Assert.Equal(status, exception.StatusCode);
        Assert.Equal(isPermanent, exception.IsPermanent);
        Assert.Equal("<ada@example.com> refused", exception.Response);
        Assert.DoesNotContain("ada@example.com", exception.ToString());
        Assert.Empty(server.Emails);
    }

    [Theory]
    [InlineData(535)]
    [InlineData(454)]
    public async Task Refused_Sign_Ins_Give_The_Status_Without_Addresses(int status)
    {
        await using var server = new SmtpServer { Responses = { ["AUTH"] = $"{status} <user@example.com> refused" } };
        await using var app = CreateApp(server, static smtp => (smtp.Username, smtp.Password) = ("user@example.com", "pass"));

        var exception = await Assert.ThrowsAsync<AuthenticationException>(() => app.Mailer.SendAsync(TestMail.Simple, Token));
        Assert.Equal($"The mail server refused the username and password with status {status}.", exception.Message);
        Assert.DoesNotContain("user@example.com", exception.ToString());
        Assert.Empty(server.Emails);
    }

    [Fact]
    public async Task Slow_Server_Times_Out()
    {
        await using var server = new SmtpServer { IsSilent = true };
        await using var app = CreateApp(server, static smtp => smtp.Timeout = TimeSpan.FromMilliseconds(200));

        var started = Stopwatch.GetTimestamp();
        var exception = await Assert.ThrowsAsync<TimeoutException>(() => app.Mailer.SendAsync(TestMail.Simple, Token));
        Assert.Equal("The mail server didn't accept the email within 0.2 seconds.", exception.Message);
        Assert.True(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Cancelling_Is_Not_A_Timeout()
    {
        await using var server = new SmtpServer { IsSilent = true };
        await using var app = CreateApp(server);
        using var cancel = new CancellationTokenSource(100);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => app.Mailer.SendAsync(TestMail.Simple, cancel.Token));
    }

    [Fact]
    public async Task Losing_The_Connection_After_The_Email_Is_Accepted_Is_Not_An_Error()
    {
        await using var server = new SmtpServer { Responses = { ["QUIT"] = null } };
        await using var app = CreateApp(server);

        await app.Mailer.SendAsync(TestMail.Simple, Token);
        Assert.Single(server.Emails);
    }

    [Fact]
    public async Task Nothing_Private_Is_Logged()
    {
        await using var server = new SmtpServer();
        await using var app = CreateApp(server);
        await app.StartAsync();
        await app.Mailer.SendAsync(TestMail.Simple, Token);

        Assert.Single(server.Emails);
        Assert.NotEmpty(app.Logs);
        Assert.DoesNotContain(app.Logs, static log => log.Contains("ada@example.com") || log.Contains("Secret"));
    }

    private static MailApp CreateApp(SmtpServer server, Action<SmtpOptions>? configure = null) => new("Production", mail =>
    {
        mail.From = new("shop@example.com", "Shop");
        mail.Smtp.Host = "127.0.0.1";
        mail.Smtp.Port = server.Port;
        mail.Smtp.Security = SmtpSecurity.None;
        configure?.Invoke(mail.Smtp);
    });
}
