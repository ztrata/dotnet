using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Mail.Tests.Views;
using Ztrata.Queues;

namespace Ztrata.Mail.Tests;

public sealed class QueuedMailTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Whole_Email_Is_Stored_As_Json_And_Sent()
    {
        var queue = new StoredQueue();
        var transport = new FlakyTransport();
        await using var app = CreateApp(transport, queue);
        await app.StartAsync();
        await app.Mailer.QueueAsync(
            new TestMail(static mail => mail
                .From("sales@example.com", "Sales").To("ada@example.com", "Ada Lovelace").To("bob@example.com")
                .Cc("carol@example.com").Bcc("dave@example.com").ReplyTo("help@example.com")
                .Subject("Olá").Text("Text ✓").Html("<p>HTML ✓</p>").Attach("a.bin", [1, 2, 3], "application/x-test")),
            Token);
        Assert.Null(await queue.FinishedAsync);

        var stored = Assert.Single(queue.Stored);
        Assert.Equal("ztrata.mail.send", stored.Name);
        using var json = JsonDocument.Parse(stored.Data);

        var message = Assert.Single(transport.Attempts);
        Assert.Equal(json.RootElement.GetProperty("Message").GetProperty("Id").GetString(), message.Id);
        Assert.Equal(json.RootElement.GetProperty("Message").GetProperty("Date").GetDateTimeOffset(), message.Date);
        Assert.Equal(("sales@example.com", "Sales"), (message.From.Email, message.From.Name));
        Assert.Equal([("ada@example.com", "Ada Lovelace"), ("bob@example.com", null)], message.To.Select(static to => (to.Email, to.Name)));
        Assert.Equal("carol@example.com", Assert.Single(message.Cc).Email);
        Assert.Equal("dave@example.com", Assert.Single(message.Bcc).Email);
        Assert.Equal("help@example.com", Assert.Single(message.ReplyTo).Email);
        Assert.Equal(("Olá", "Text ✓", "<p>HTML ✓</p>"), (message.Subject, message.Text, message.Html));

        var attachment = Assert.Single(message.Attachments);
        Assert.Equal(("a.bin", "application/x-test"), (attachment.Name, attachment.ContentType));
        Assert.Equal([1, 2, 3], attachment.Content);
    }

    [Fact]
    public async Task Email_Is_Rendered_Before_It_Is_Queued()
    {
        var queue = new StoredQueue();
        await using var app = CreateApp(new FlakyTransport(), queue);

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.QueueAsync(new ViewMail<DeafEmail>(), Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.QueueAsync(new TestMail(static mail => mail.Text("Hi")), Token));
        Assert.Empty(queue.Stored);

        await app.Mailer.QueueAsync(new ViewMail<PlainEmail>(), Token);
        Assert.Contains("Hello", Assert.Single(queue.Stored).Data);
    }

    [Fact]
    public async Task Failed_Email_Is_Retried_With_A_Growing_Delay_And_The_Same_Id()
    {
        var queue = new StoredQueue();
        var transport = new FlakyTransport(new IOException("Down"), new MailRefusedException(451, "Later"), new TimeoutException());
        await using var app = CreateApp(transport, queue);
        await app.StartAsync();
        await app.Mailer.QueueAsync(TestMail.Simple, Token);

        Assert.Null(await queue.FinishedAsync);
        Assert.Equal(4, transport.Attempts.Count);
        Assert.Single(transport.Attempts.Select(static message => message.Id).Distinct());
        Assert.Equal([30, 60, 120], queue.Delays.Select(static delay => delay.TotalSeconds));
    }

    [Theory]
    [InlineData(null, 5)]
    [InlineData("2", 2)]
    [InlineData("0", 0)]
    public async Task Number_Of_Retries_Can_Be_Set(string? setting, int retries)
    {
        var queue = new StoredQueue();
        var transport = new FlakyTransport([.. Enumerable.Repeat(new IOException("Down"), 10)]);
        await using var app = CreateApp(transport, queue, setting is null ? null : new() { ["Mail:Retries"] = setting });
        await app.StartAsync();
        await app.Mailer.QueueAsync(TestMail.Simple, Token);

        Assert.IsType<IOException>(await queue.FinishedAsync);
        Assert.Equal(retries + 1, transport.Attempts.Count);
    }

    [Fact]
    public async Task Email_That_Is_Refused_For_Good_Is_Not_Retried()
    {
        var queue = new StoredQueue();
        var transport = new FlakyTransport(new MailRefusedException(550, "<ada@example.com> doesn't exist"));
        await using var app = CreateApp(transport, queue);
        await app.StartAsync();
        await app.Mailer.QueueAsync(TestMail.Simple, Token);

        Assert.IsType<MailRefusedException>(await queue.FinishedAsync);
        Assert.Single(transport.Attempts);
        Assert.Empty(queue.Delays);
        Assert.DoesNotContain(app.Logs, static log => log.Contains("ada@example.com") || log.Contains("Secret"));
    }

    [Fact]
    public async Task Queue_In_Memory_Saves_Emails_As_Files_In_Development()
    {
        var transport = new FlakyTransport();
        await using var app = new MailApp(
            "Development",
            static mail => mail.From = new("shop@example.com"),
            addServices: services => services.AddSingleton<IMailTransport>(transport));
        await app.StartAsync();
        await app.Mailer.QueueAsync(TestMail.Simple, Token);

        // Stopping lets the queue finish.
        await app.StopAsync();
        Assert.Single(app.SavedFiles);
        Assert.Empty(transport.Attempts);
    }

    [Fact]
    public async Task Queue_Middleware_Can_Send_Emails()
    {
        var queue = new StoredQueue();
        var transport = new FlakyTransport();
        await using var app = new MailApp(
            "Production",
            static mail => mail.From = new("shop@example.com"),
            addServices: services => services
                .AddSingleton<IMailTransport>(transport)
                .AddSingleton<IQueueDriver>(queue)
                .AddSingleton<IJobMiddleware, SendBeforeJob>());
        await app.StartAsync();
        await app.Mailer.QueueAsync(TestMail.Simple, Token);

        Assert.Null(await queue.FinishedAsync);
        Assert.Equal(2, transport.Attempts.Count);
    }

    [Fact]
    public async Task App_Does_Not_Start_With_Negative_Retries()
    {
        await using var app = new MailApp("Development", static mail => mail.Retries = -1);
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(app.StartAsync);
        Assert.Equal("Mail:Retries must be zero or more.", exception.Message);
    }

    private static MailApp CreateApp(FlakyTransport transport, StoredQueue queue, Dictionary<string, string?>? settings = null) => new(
        "Production",
        static mail => mail.From = new("shop@example.com"),
        settings,
        services => services.AddSingleton<IMailTransport>(transport).AddSingleton<IQueueDriver>(queue));

    /// <summary>Sends an email of its own before each job.</summary>
    private sealed class SendBeforeJob(IMailer mailer) : IJobMiddleware
    {
        public void OnDispatch(IShouldQueue job, IDictionary<string, string> details)
        {
        }

        public async Task InvokeAsync(JobContext context, Func<Task> next)
        {
            await mailer.SendAsync(TestMail.Simple, context.CancellationToken);
            await next();
        }
    }

    /// <summary>Throws each of the errors once, and then accepts emails.</summary>
    private sealed class FlakyTransport(params Exception[] errors) : IMailTransport
    {
        private readonly ConcurrentQueue<Exception> _errors = new(errors);

        public ConcurrentQueue<MailMessage> Attempts { get; } = [];

        public Task SendAsync(MailMessage message, CancellationToken cancellationToken)
        {
            Attempts.Enqueue(message);
            return _errors.TryDequeue(out var error) ? Task.FromException(error) : Task.CompletedTask;
        }
    }
}
