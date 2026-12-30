using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Queues;

namespace Ztrata.Mail.Tests.Views;

public sealed class ViewTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Component_Gets_The_Email_Services_And_Layout()
    {
        var transport = new RecordingTransport();
        await using var app = CreateApp(transport);
        await app.Mailer.SendAsync(new OrderMail("Ada <script>", 7), Token);

        var message = Assert.Single(transport.Sent);
        Assert.StartsWith("<!DOCTYPE html><html", message.Html);
        Assert.Contains(">Hi Ada &lt;script&gt;!</h1>", message.Html);
        Assert.Contains("""href="https://shop.example.com/orders/7" style="color: #2563eb; color: #fff; background: #000">""", message.Html);
        Assert.Contains("""<td class="mail-content" style="padding: 32px;""", message.Html);
        Assert.Contains(".button:hover {", message.Html);
        Assert.Contains("@media print {", message.Html);
        Assert.Contains("@media (max-width: 600px) {", message.Html);
        Assert.Equal(
            "Hi Ada <script>!\n\nYour order has shipped.\n\nSee your order (https://shop.example.com/orders/7)", message.Text);
    }

    [Fact]
    public async Task Emails_Are_Rendered_In_Jobs()
    {
        var transport = new RecordingTransport();
        await using var app = CreateApp(transport);
        await app.StartAsync();
        await new SendOrderMail("Ada").DispatchAsync(app.Services.GetRequiredService<IQueue>(), Token);

        Assert.Contains("Hi Ada!", (await transport.FirstAsync.WaitAsync(TimeSpan.FromSeconds(30), Token)).Html);
    }

    [Fact]
    public async Task Emails_Can_Set_Their_Own_Text_And_Leave_Out_The_Layout()
    {
        var transport = new RecordingTransport();
        await using var app = CreateApp(transport);
        await app.Mailer.SendAsync(new ViewMail<PlainEmail>("My text"), Token);

        var message = Assert.Single(transport.Sent);
        Assert.Equal("My text", message.Text);
        Assert.Equal("<!DOCTYPE html><html><head></head><body><p>Hello</p>", message.Html![..(message.Html!.IndexOf("</p>") + 4)]);
    }

    [Fact]
    public async Task Component_Must_Accept_The_Email()
    {
        await using var app = CreateApp(new RecordingTransport());

        var missing = await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.SendAsync(new ViewMail<DeafEmail>(), Token));
        Assert.StartsWith("DeafEmail can't show ViewMail", missing.Message);

        var other = await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.SendAsync(new ViewMail<OrderEmail>(), Token));
        Assert.StartsWith("OrderEmail can't show ViewMail", other.Message);
    }

    [Fact]
    public async Task Layout_Inside_Itself_Is_A_Clear_Error()
    {
        await using var app = CreateApp(new RecordingTransport());
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.SendAsync(new ViewMail<LoopingEmail>(), Token));
        Assert.StartsWith("The layout LoopingLayout is inside itself.", exception.Message);
    }

    [Fact]
    public async Task Relative_Link_Without_A_Base_Url_Is_An_Error_That_Leaves_Out_The_Link()
    {
        await using var app = CreateApp(new RecordingTransport(), baseUrl: null);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => app.Mailer.SendAsync(new OrderMail("Ada", 7), Token));
        Assert.StartsWith("OrderMail has a relative link in <a href>", exception.Message);
        Assert.DoesNotContain("/orders/7", exception.Message);
    }

    [Theory]
    [InlineData("/shop")]
    [InlineData("ftp://example.com")]
    [InlineData("https://example.com?a=1")]
    public async Task App_Does_Not_Start_With_A_Wrong_Base_Url(string url)
    {
        await using var app = new MailApp("Development", settings: new() { ["Mail:BaseUrl"] = url });
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(app.StartAsync);
        Assert.StartsWith("Mail:BaseUrl must be", exception.Message);
    }

    private static MailApp CreateApp(RecordingTransport transport, string? baseUrl = "https://shop.example.com") => new(
        "Production",
        static mail => mail.From = new("shop@example.com"),
        new() { ["Mail:BaseUrl"] = baseUrl },
        services => services.AddSingleton<IMailTransport>(transport).AddScoped<IGreeter, Greeter>());

    private sealed class RecordingTransport : IMailTransport
    {
        private readonly TaskCompletionSource<MailMessage> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<MailMessage> Sent { get; } = [];

        public Task<MailMessage> FirstAsync => _first.Task;

        public Task SendAsync(MailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);
            _first.TrySetResult(message);
            return Task.CompletedTask;
        }
    }
}
