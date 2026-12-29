using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ztrata.Mail;

/// <summary>Saves emails as pages to open in a browser, for development.</summary>
internal sealed partial class FileTransport(IHostEnvironment environment, ILogger<FileTransport> logger) : IMailTransport
{
    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken)
    {
        var folder = Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, ".ztrata", "mail")).FullName;

        // Keeps the emails out of Git, as they can hold private links.
        await File.WriteAllTextAsync(Path.Combine(folder, ".gitignore"), "*\n", cancellationToken);

        var name = $"{message.Date.ToLocalTime():yyyy-MM-dd_HH-mm-ss}_{Guid.NewGuid().ToString("N")[..8]}.html";
        var path = Path.Combine(folder, name);
        await File.WriteAllTextAsync(path, MailPage.Render(message), cancellationToken);
        LogSaved(new Uri(path).AbsoluteUri);
    }

    [LoggerMessage(LogLevel.Information, "Saved an email instead of sending it. Open it in a browser: {Url}")]
    private partial void LogSaved(string url);
}
