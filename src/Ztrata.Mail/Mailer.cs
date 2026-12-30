using Microsoft.Extensions.DependencyInjection;
using Ztrata.Queues;

namespace Ztrata.Mail;

internal sealed class Mailer(IServiceProvider services, MailRenderer renderer, MailDelivery delivery) : IMailer
{
    public async Task SendAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        var message = await renderer.RenderAsync(mail);
        await delivery.SendAsync(message, cancellationToken);
    }

    public async Task QueueAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        var message = await renderer.RenderAsync(mail);

        // Not in the constructor, as the queue needs its middleware, which may itself send emails.
        var queue = services.GetRequiredService<IQueue>();
        await queue.EnqueueAsync(new SendQueuedMail(message), cancellationToken);
    }
}
