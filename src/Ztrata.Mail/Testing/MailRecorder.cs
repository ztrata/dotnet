using System.Collections.Concurrent;

namespace Ztrata.Mail;

/// <summary>The emails recorded by <see cref="FakeMailExtensions.FakeMail"/> for one test app.</summary>
public sealed class MailRecorder
{
    private readonly ConcurrentQueue<RecordedMail> _sent = new();
    private readonly ConcurrentQueue<RecordedMail> _queued = new();

    internal MailRecorder() { }

    /// <summary>A snapshot of the emails sent with <see cref="IMailer.SendAsync"/>.</summary>
    public IReadOnlyList<RecordedMail> Sent => _sent.ToArray();

    /// <summary>A snapshot of the emails queued with <see cref="IMailer.QueueAsync"/>.</summary>
    public IReadOnlyList<RecordedMail> Queued => _queued.ToArray();

    internal void RecordSent(RecordedMail mail) => _sent.Enqueue(mail);
    internal void RecordQueued(RecordedMail mail) => _queued.Enqueue(mail);
}
