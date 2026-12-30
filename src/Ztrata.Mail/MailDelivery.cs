using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail;

/// <summary>Hands finished emails to the transport that the app uses.</summary>
internal sealed class MailDelivery(IServiceProvider services, IOptions<MailOptions> options, IHostEnvironment environment)
{
    public Task SendAsync(MailMessage message, CancellationToken cancellationToken) => FindTransport().SendAsync(message, cancellationToken);

    /// <summary>In development, not even a transport from another package is used, so that nobody gets an email by accident.</summary>
    private IMailTransport FindTransport() =>
        options.Value.SavesFiles(environment)
            ? services.GetRequiredService<FileTransport>()
            : services.GetService<IMailTransport>() ?? services.GetRequiredService<SmtpTransport>();
}
