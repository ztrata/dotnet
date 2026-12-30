using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Ztrata;
using Ztrata.Mail;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class MailExtensions
{
    /// <summary>
    /// Lets the app send emails with <see cref="IMailer"/>. Settings come from <c>Mail</c> in the app's configuration, and then from
    /// <paramref name="configure"/>. In development, emails are saved as files instead.
    /// </summary>
    public static ZOptions UseMail(this ZOptions options, Action<MailOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Read configuration once, including when FakeMail() has already installed the test mailer.
        var services = options.Services;
        if (services.All(static service => service.ServiceType != typeof(MailDelivery))
            && services.All(static service => service.ServiceType != typeof(IMailer) || service.ImplementationType == typeof(FakeMailer)))
        {
            services.AddOptions<MailOptions>().BindConfiguration("Mail").ValidateOnStart();
            services.AddSingleton<IValidateOptions<MailOptions>, MailOptionsCheck>();
            services.TryAddSingleton<FileTransport>();
            services.TryAddSingleton<SmtpTransport>();
            services.TryAddSingleton<MailRenderer>();
            services.AddSingleton<MailDelivery>();
            services.TryAddSingleton<IMailer, Mailer>();
            SendQueuedMail.Register(services);
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return options;
    }
}
