using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail;

internal sealed class Mailer(IServiceProvider services, IOptions<MailOptions> options, IHostEnvironment environment) : IMailer
{
    public async Task SendAsync(Mailable mail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mail);
        var message = mail.ToMessage(options.Value.From);
        await FindTransport().SendAsync(message, cancellationToken);
    }

    /// <summary>In development, not even a transport from another package is used, so that nobody gets an email by accident.</summary>
    private IMailTransport FindTransport() =>
        options.Value.SavesFiles(environment)
            ? services.GetRequiredService<FileTransport>()
            : services.GetService<IMailTransport>() ?? services.GetRequiredService<SmtpTransport>();
}
