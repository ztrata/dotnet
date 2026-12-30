using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Queues;

namespace Ztrata.Mail;

internal sealed class Mailer(IServiceProvider services, IOptions<MailOptions> options, MailDelivery delivery) : IMailer
{
    public async Task SendAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mail);
        var message = await CreateMessageAsync(mail);
        await delivery.SendAsync(message, cancellationToken);
    }

    public async Task QueueAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mail);
        var message = await CreateMessageAsync(mail);

        // Not in the constructor, as the queue needs its middleware, which may itself send emails.
        var queue = services.GetRequiredService<IQueue>();
        await queue.EnqueueAsync(new SendQueuedMail(message), cancellationToken);
    }

    private async Task<MailMessage> CreateMessageAsync(Mailable mail)
    {
        var builder = mail.Write();
        if (builder.Component is { } component)
        {
            // Before the work of rendering it.
            builder.ThrowIfIncomplete(options.Value.From);

            // As in a job, the component gets services of its own. There may not be a request to take them from.
            await using var scope = services.CreateAsyncScope();
            var html = await MailView.RenderAsync(component, mail, scope.ServiceProvider);
            builder.SetRendered(MailHtml.Finish(html, mail.GetType().Name, options.Value.BaseUrl));
        }

        return builder.ToMessage(options.Value.From);
    }
}
