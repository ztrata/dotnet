using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail;

internal sealed class Mailer(IServiceProvider services, IOptions<MailOptions> options, IHostEnvironment environment) : IMailer
{
    public async Task SendAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mail);
        var message = await CreateMessageAsync(mail);
        await FindTransport().SendAsync(message, cancellationToken);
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

    /// <summary>In development, not even a transport from another package is used, so that nobody gets an email by accident.</summary>
    private IMailTransport FindTransport() =>
        options.Value.SavesFiles(environment)
            ? services.GetRequiredService<FileTransport>()
            : services.GetService<IMailTransport>() ?? services.GetRequiredService<SmtpTransport>();
}
