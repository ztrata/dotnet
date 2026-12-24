using Ztrata.DependencyInjection;

namespace Ztrata.Kitchen.Services;

public interface IMailer
{
    Task SendAsync(string recipient, string message, CancellationToken cancellationToken);
}

/// <summary>Logs messages instead of sending them.</summary>
[Singleton]
public class LogMailer(ILogger<LogMailer> logger) : IMailer
{
    public Task SendAsync(string recipient, string message, CancellationToken cancellationToken)
    {
        logger.LogInformation("To {Recipient}: {Message}", recipient, message);
        return Task.CompletedTask;
    }
}
