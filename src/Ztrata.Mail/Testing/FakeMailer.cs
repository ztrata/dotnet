namespace Ztrata.Mail;

internal sealed class FakeMailer(MailRenderer renderer, MailRecorder recorder) : IMailer
{
    private static readonly MailAddress FallbackFrom = new("mail@example.test");
    private static readonly Uri FallbackBaseUrl = new("https://example.test");

    public async Task SendAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var message = await renderer.RenderAsync(mail, FallbackFrom, FallbackBaseUrl);
        cancellationToken.ThrowIfCancellationRequested();
        recorder.RecordSent(new(mail.GetType(), message));
    }

    public async Task QueueAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var message = await renderer.RenderAsync(mail, FallbackFrom, FallbackBaseUrl);
        cancellationToken.ThrowIfCancellationRequested();
        recorder.RecordQueued(new(mail.GetType(), message));
    }
}
