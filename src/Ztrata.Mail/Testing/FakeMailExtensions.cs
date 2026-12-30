using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ztrata.Mail;

public static class FakeMailExtensions
{
    /// <summary>Replaces the app's mailer with one that renders and records emails for tests.</summary>
    public static MailRecorder FakeMail(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.LastOrDefault(static service => service.ServiceType == typeof(MailRecorder))?.ImplementationInstance is MailRecorder existing)
        {
            return existing;
        }

        var recorder = new MailRecorder();
        services.AddSingleton(recorder);
        services.AddOptions();
        services.TryAddSingleton<MailRenderer>();
        services.RemoveAll<IMailer>();
        services.AddSingleton<IMailer, FakeMailer>();
        return recorder;
    }
}
