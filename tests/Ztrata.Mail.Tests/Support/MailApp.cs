using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Mail.Tests;

/// <summary>An app with mail, in a folder of its own.</summary>
internal sealed class MailApp : IAsyncDisposable, ILoggerProvider, ILogger
{
    private readonly WebApplication _app;

    public MailApp(
        string environment,
        Action<MailOptions>? configure = null,
        Dictionary<string, string?>? settings = null,
        Action<IServiceCollection>? addServices = null,
        Action<IServiceCollection>? replaceServices = null)
    {
        Folder = Directory.CreateTempSubdirectory("ztrata-mail-").FullName;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment, ContentRootPath = Folder });
        builder.Configuration.AddInMemoryCollection(settings ?? []);
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Trace).AddProvider(this);
        builder.WebHost.UseTestServer();
        addServices?.Invoke(builder.Services);
        builder.AddZtrata(options => options.UseMail(configure).UseMail());
        replaceServices?.Invoke(builder.Services);
        _app = builder.Build();
        _app.UseZtrata();
    }

    public string Folder { get; }

    public ConcurrentQueue<string> Logs { get; } = [];

    public IServiceProvider Services => _app.Services;

    public IMailer Mailer => _app.Services.GetRequiredService<IMailer>();

    public string[] SavedFiles =>
        Directory.Exists(Path.Combine(Folder, ".ztrata", "mail")) ? Directory.GetFiles(Path.Combine(Folder, ".ztrata", "mail"), "*.html") : [];

    public Task StartAsync() => _app.StartAsync(TestContext.Current.CancellationToken);

    public Task StopAsync() => _app.StopAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        Directory.Delete(Folder, recursive: true);
    }

    ILogger ILoggerProvider.CreateLogger(string categoryName) => this;

    IDisposable? ILogger.BeginScope<TState>(TState state) => null;

    bool ILogger.IsEnabled(LogLevel logLevel) => true;

    void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Logs.Enqueue($"{formatter(state, exception)} {exception}");

    void IDisposable.Dispose()
    {
    }
}
