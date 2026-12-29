using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail.Tests;

public sealed class SetupTests
{
    private static readonly MailAddress Sender = new("shop@example.com", "Shop");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Development_Saves_Emails_Instead_Of_Sending_Them()
    {
        // Settings for SMTP, or a transport from another package, aren't enough to email real people.
        await using var server = new SmtpServer();
        var transport = new RecordingTransport();
        await using var app = new MailApp(
            "Development",
            mail => (mail.From, mail.Smtp.Host, mail.Smtp.Port) = (Sender, "127.0.0.1", server.Port),
            addServices: services => services.AddSingleton<IMailTransport>(transport));
        await app.StartAsync();
        await app.Mailer.SendAsync(
            new TestMail(static mail => mail
                .To("ada@example.com", "Ada <script>").Bcc("dave@example.com").Subject("Secret & subject")
                .Text("a < b").Html("<p title=\"x\">Hi</p>").Attach("a.txt", [1, 2, 3])),
            Token);

        Assert.Empty(server.Commands);
        Assert.Empty(transport.Sent);

        var path = Assert.Single(app.SavedFiles);
        var page = await File.ReadAllTextAsync(path, Token);
        Assert.Contains("<h1>Secret &amp; subject</h1>", page);
        Assert.Contains("Ada &lt;script&gt; &lt;ada@example.com&gt;", page);
        Assert.Contains("<dt>BCC</dt><dd>dave@example.com</dd>", page);
        Assert.Contains("a &lt; b", page);
        Assert.Contains("&lt;p title=&quot;x&quot;&gt;Hi&lt;/p&gt;", page);
        Assert.Contains("href=\"data:text/plain;base64,AQID\"", page);

        Assert.Single(app.Logs, log => log.Contains(new Uri(path).AbsoluteUri));
        Assert.DoesNotContain(app.Logs, static log => log.Contains("ada@example.com") || log.Contains("Secret"));
        Assert.Equal("*\n", await File.ReadAllTextAsync(Path.Combine(Path.GetDirectoryName(path)!, ".gitignore"), Token));
    }

    [Fact]
    public async Task Development_Can_Save_Many_Emails_At_Once()
    {
        await using var app = new MailApp("Development", static mail => mail.From = Sender);
        await Parallel.ForEachAsync(
            Enumerable.Range(0, 200),
            new ParallelOptions { MaxDegreeOfParallelism = 32, CancellationToken = Token },
            async (_, token) => await app.Mailer.SendAsync(TestMail.Simple, token));

        var files = app.SavedFiles;
        Assert.Equal(200, files.Length);
        Assert.Equal("*\n", await File.ReadAllTextAsync(Path.Combine(Path.GetDirectoryName(files[0])!, ".gitignore"), Token));
    }

    [Fact]
    public async Task Development_Can_Send_Emails()
    {
        await using var server = new SmtpServer();
        await using var app = new MailApp("Development", mail =>
        {
            mail.From = Sender;
            mail.SendInDevelopment = true;
            (mail.Smtp.Host, mail.Smtp.Port, mail.Smtp.Security) = ("127.0.0.1", server.Port, SmtpSecurity.None);
        });
        await app.Mailer.SendAsync(TestMail.Simple, Token);

        Assert.Single(server.Emails);
        Assert.Empty(app.SavedFiles);
    }

    [Fact]
    public async Task Settings_Come_From_The_Configuration_And_Then_From_Code()
    {
        await using var server = new SmtpServer();
        await using var app = new MailApp(
            "Production",
            mail => mail.Smtp.Port = server.Port,
            new()
            {
                ["Mail:From:Email"] = "config@example.com",
                ["Mail:From:Name"] = "Config",
                ["Mail:Smtp:Host"] = "127.0.0.1",
                ["Mail:Smtp:Port"] = "1",
                ["Mail:Smtp:Security"] = "None",
                ["Mail:Smtp:Username"] = "user",
                ["Mail:Smtp:Password"] = "pass",
                ["Mail:Smtp:Timeout"] = "00:00:10",
            });
        await app.StartAsync();
        await app.Mailer.SendAsync(TestMail.Simple, Token);

        Assert.Contains("From: Config <config@example.com>", Assert.Single(server.Emails));
        Assert.Contains(server.Commands, static c => c.StartsWith("AUTH"));
    }

    [Fact]
    public async Task App_Does_Not_Start_Without_A_Transport()
    {
        await using var production = new MailApp("Production");
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(production.StartAsync);
        Assert.StartsWith("The app has no way to send emails in the Production environment.", exception.Message);

        await using var sending = new MailApp("Development", static mail => mail.SendInDevelopment = true);
        await Assert.ThrowsAsync<OptionsValidationException>(sending.StartAsync);

        await using var saving = new MailApp("Development");
        await saving.StartAsync();
    }

    [Fact]
    public async Task App_Does_Not_Start_With_Wrong_Smtp_Settings()
    {
        await using var app = new MailApp("Production", static mail =>
        {
            mail.Smtp.Host = "smtp.example.com";
            mail.Smtp.Port = 0;
            mail.Smtp.Timeout = TimeSpan.Zero;
            mail.Smtp.Username = "user";
        });

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(app.StartAsync);
        Assert.Equal(3, exception.Failures.Count());
    }

    [Fact]
    public async Task Other_Transports_Replace_Smtp()
    {
        var transport = new RecordingTransport();
        await using var app = new MailApp(
            "Production", static mail => mail.From = Sender, addServices: services => services.AddSingleton<IMailTransport>(transport));
        await app.StartAsync();
        await app.Mailer.SendAsync(TestMail.Simple, Token);

        Assert.Equal("ada@example.com", Assert.Single(transport.Sent).To[0].Email);
    }

    private sealed class RecordingTransport : IMailTransport
    {
        public List<MailMessage> Sent { get; } = [];

        public Task SendAsync(MailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }
}
