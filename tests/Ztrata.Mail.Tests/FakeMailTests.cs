using Microsoft.Extensions.DependencyInjection;
using Ztrata.Mail.Tests.Views;
using Ztrata.Queues;

namespace Ztrata.Mail.Tests;

public sealed class FakeMailTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Test_Services_Record_Complete_Messages_Without_SMTP_Or_Queueing_Jobs()
    {
        var queue = new StoredQueue();
        MailRecorder recorder = null!;
        await using var app = new MailApp(
            "Production",
            addServices: services => services.AddSingleton<IQueueDriver>(queue).AddScoped<IGreeter, Greeter>(),
            replaceServices: services => recorder = services.FakeMail());
        await app.StartAsync();

        await app.Mailer.SendAsync(new TestMail(static mail => mail
            .To("ada@example.com", "Ada").Cc("grace@example.com").Bcc("linus@example.com").ReplyTo("help@example.com")
            .Subject("Welcome, Ada").Text("Welcome!").Html("<p>Welcome!</p>").Attach("hello.txt", [1, 2, 3])), Token);
        await app.Mailer.QueueAsync(new OrderMail("Ada", 7), Token);

        var sent = Assert.Single(recorder.Sent);
        Assert.Equal(typeof(TestMail), sent.MailableType);
        Assert.Equal("mail@example.test", sent.From.Email);
        var recipient = Assert.Single(sent.To);
        Assert.Equal(("ada@example.com", "Ada"), (recipient.Email, recipient.Name));
        Assert.Equal("grace@example.com", Assert.Single(sent.Cc).Email);
        Assert.Equal("linus@example.com", Assert.Single(sent.Bcc).Email);
        Assert.Equal("help@example.com", Assert.Single(sent.ReplyTo).Email);
        Assert.Equal(("Welcome, Ada", "Welcome!", "<p>Welcome!</p>"), (sent.Subject, sent.Text, sent.Html));
        var attachment = Assert.Single(sent.Attachments);
        Assert.Equal(("hello.txt", "text/plain"), (attachment.Name, attachment.ContentType));
        Assert.Equal([1, 2, 3], attachment.Content);

        var queued = Assert.Single(recorder.Queued);
        Assert.Equal(typeof(OrderMail), queued.MailableType);
        Assert.Contains("Hi Ada!", queued.Html);
        Assert.Contains("href=\"https://example.test/orders/7\"", queued.Html);
        Assert.Contains("See your order (https://example.test/orders/7)", queued.Text);
        Assert.Empty(queue.Stored);
        Assert.Empty(app.SavedFiles);
    }

    [Fact]
    public async Task Failed_Renders_Are_Not_Recorded()
    {
        MailRecorder recorder = null!;
        await using var app = new MailApp("Production", replaceServices: services => recorder = services.FakeMail());
        await app.StartAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.SendAsync(new ViewMail<DeafEmail>(), Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.QueueAsync(new ViewMail<DeafEmail>(), Token));

        Assert.Empty(recorder.Sent);
        Assert.Empty(recorder.Queued);
    }

    [Fact]
    public async Task Recordings_Are_Per_App_And_Support_Concurrent_Sends()
    {
        MailRecorder firstRecorder = null!;
        MailRecorder secondRecorder = null!;
        await using var first = new MailApp(
            "Development",
            mail => mail.From = new("app@example.com"),
            addServices: services => firstRecorder = services.FakeMail());
        await using var second = new MailApp("Development", replaceServices: services => secondRecorder = services.FakeMail());
        await Task.WhenAll(first.StartAsync(), second.StartAsync());

        await Parallel.ForEachAsync(Enumerable.Range(0, 50), Token,
            async (_, token) => await first.Mailer.SendAsync(TestMail.Simple, token));
        await second.Mailer.QueueAsync(TestMail.Simple, Token);

        Assert.Equal(50, firstRecorder.Sent.Count);
        Assert.All(firstRecorder.Sent, message => Assert.Equal("app@example.com", message.From.Email));
        Assert.Empty(firstRecorder.Queued);
        Assert.Empty(secondRecorder.Sent);
        Assert.Single(secondRecorder.Queued);
        Assert.Empty(first.SavedFiles);
    }
}
