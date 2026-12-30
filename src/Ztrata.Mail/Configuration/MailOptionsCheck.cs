using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail;

/// <summary>Stops the app at startup if it couldn't send emails, instead of when the first one is sent.</summary>
internal sealed class MailOptionsCheck(IHostEnvironment environment, IServiceProviderIsService services) : IValidateOptions<MailOptions>
{
    public ValidateOptionsResult Validate(string? name, MailOptions options)
    {
        if (options.BaseUrl is { } url
            && (!url.IsAbsoluteUri || url.Scheme is not ("http" or "https") || url.Query.Length > 0 || url.Fragment.Length > 0))
        {
            return ValidateOptionsResult.Fail("Mail:BaseUrl must be the app's whole address, such as https://example.com.");
        }

        if (options.Retries < 0)
        {
            return ValidateOptionsResult.Fail("Mail:Retries must be zero or more.");
        }

        // Only the SMTP transport needs these settings.
        if (options.SavesFiles(environment) || services.IsService(typeof(IMailTransport)) || services.IsService(typeof(MailRecorder)))
        {
            return ValidateOptionsResult.Success;
        }

        var smtp = options.Smtp;
        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            return ValidateOptionsResult.Fail(
                $"The app has no way to send emails in the {environment.EnvironmentName} environment. "
                + "Set Mail:Smtp:Host in its configuration, or mail.Smtp.Host in UseMail().");
        }

        var errors = new List<string>();
        if (smtp.Port is < 1 or > 65535)
        {
            errors.Add("Mail:Smtp:Port must be from 1 to 65535.");
        }

        if (!Enum.IsDefined(smtp.Security))
        {
            errors.Add("Mail:Smtp:Security must be Auto, Tls, StartTls or None.");
        }

        if (smtp.Timeout <= TimeSpan.Zero || smtp.Timeout > TimeSpan.FromDays(1))
        {
            errors.Add("Mail:Smtp:Timeout must be more than zero, and at most one day.");
        }

        if (string.IsNullOrEmpty(smtp.Username) != string.IsNullOrEmpty(smtp.Password))
        {
            errors.Add("Mail:Smtp:Username and Mail:Smtp:Password must be set together, or both left out.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
