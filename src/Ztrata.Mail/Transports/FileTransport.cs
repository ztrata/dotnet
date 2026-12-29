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
        IgnoreInGit(Path.Combine(folder, ".gitignore"));

        var name = $"{message.Date.ToLocalTime():yyyy-MM-dd_HH-mm-ss}_{Guid.NewGuid().ToString("N")[..8]}.html";
        var path = Path.Combine(folder, name);
        await File.WriteAllTextAsync(path, MailPage.Render(message), cancellationToken);
        LogSaved(new Uri(path).AbsoluteUri);
    }

    private static void IgnoreInGit(string path)
    {
        if (new FileInfo(path) is { Exists: true, Length: > 0 })
        {
            return;
        }

        // Shared, as emails that are saved at the same time can all get here. They write the same, so the order doesn't matter.
        using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
        file.Write("*\n"u8);
    }

    [LoggerMessage(LogLevel.Information, "Saved an email instead of sending it. Open it in a browser: {Url}")]
    private partial void LogSaved(string url);
}
