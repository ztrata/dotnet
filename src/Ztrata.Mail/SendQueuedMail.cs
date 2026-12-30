using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Queues;

namespace Ztrata.Mail;

/// <summary>
/// Sends an email that <see cref="IMailer.QueueAsync"/> has rendered. The email already has its <c>Message-ID</c>,
/// so that is the same for every attempt.
/// </summary>
/// <remarks>Queues can store it, so emails that are already queued must stay readable if this or <see cref="MailMessage"/> changes.</remarks>
[JobName("ztrata.mail.send")]
internal sealed class SendQueuedMail(MailMessage message) : IShouldQueue
{
    /// <summary>How many seconds to wait before the first retry. The wait doubles each time.</summary>
    private const int RetryDelay = 30;

    public MailMessage Message { get; } = message;

    /// <summary>Apps don't have to declare the job, as the code generated for them only has their own.</summary>
    public static void Register(IServiceCollection services) => JobRegistration.AddJob<SendQueuedMail>(
        services,
        static (job, provider, token) => provider.GetRequiredService<MailDelivery>().SendAsync(job.Message, token),
        static provider => provider.GetRequiredService<IOptions<MailOptions>>().Value.Retries,
        RetryDelay,
        static exception => exception is not MailRefusedException { IsPermanent: true });
}
