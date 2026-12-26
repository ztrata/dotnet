using System.Net;
using System.Reflection;
using System.Reflection.Metadata;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ztrata.Inertia.Tests;

/// <summary>Sets a variable of the whole process, so no other tests run at the same time.</summary>
[CollectionDefinition(nameof(HotDataReloadTests), DisableParallelization = true)]
[Collection(nameof(HotDataReloadTests))]
public sealed class HotDataReloadTests : IAsyncLifetime
{
    private readonly string? _watch = Environment.GetEnvironmentVariable("DOTNET_WATCH");
    private readonly Channel<string> _requests = Channel.CreateUnbounded<string>();
    private readonly WebApplication _vite = CreateServer("Production");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Environment.SetEnvironmentVariable("DOTNET_WATCH", "1");
        _vite.Run(async context =>
        {
            await _requests.Writer.WriteAsync($"{context.Request.Method} {context.Request.Path}");
            context.Response.StatusCode = context.Request.Path.StartsWithSegments("/missing")
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status204NoContent;
        });
        await _vite.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        Environment.SetEnvironmentVariable("DOTNET_WATCH", _watch);
        await _vite.DisposeAsync();
    }

    [Fact]
    public async Task Vite_Is_Told_When_The_App_Starts_And_After_Each_Hot_Reload()
    {
        await using var app = await StartAppAsync();
        Assert.Equal("POST /@ztrata/reload", await ReadAsync());

        ApplyHotReload();
        Assert.Equal("POST /@ztrata/reload", await ReadAsync());

        await app.StopAsync(Token);
        ApplyHotReload();
        await AssertNothingAsync();
    }

    [Fact]
    public async Task Vite_Is_Told_Under_Its_Base()
    {
        await using var app = await StartAppAsync(static vite => vite.DevServer += "/frontend/");

        Assert.Equal("POST /frontend/@ztrata/reload", await ReadAsync());
    }

    [Fact]
    public async Task A_Failed_Response_Is_Logged()
    {
        var warnings = new WarningProvider();
        await using var app = await StartAppAsync(static vite => vite.DevServer += "/missing", logger: warnings);

        var warning = await warnings.Messages.Reader.ReadAsync(Token).AsTask().WaitAsync(TimeSpan.FromSeconds(10), Token);

        Assert.Contains($"'{_vite.Urls.Single()}/missing/@ztrata/reload' responded with 404", warning);
    }

    [Fact]
    public async Task It_Can_Be_Turned_Off()
    {
        await using var app = await StartAppAsync(static vite => vite.HotDataReload = false);

        ApplyHotReload();

        await AssertNothingAsync();
    }

    [Theory]
    [InlineData("Production", "1")]
    [InlineData("Development", null)]
    public async Task It_Is_Only_Used_In_Development_With_Dotnet_Watch(string environment, string? watch)
    {
        Environment.SetEnvironmentVariable("DOTNET_WATCH", watch);
        await using var app = await StartAppAsync(environment: environment);

        ApplyHotReload();

        await AssertNothingAsync();
    }

    [Fact]
    public async Task The_App_Works_When_Vite_Does_Not_Respond()
    {
        await _vite.StopAsync(Token);
        await using var app = await StartAppAsync();

        ApplyHotReload();

        using var client = new HttpClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{app.Urls.Single()}/items", Token)).StatusCode);
    }

    private async Task<string> ReadAsync() =>
        await _requests.Reader.ReadAsync(Token).AsTask().WaitAsync(TimeSpan.FromSeconds(10), Token);

    private async Task AssertNothingAsync()
    {
        await Task.Delay(300, Token);
        Assert.False(_requests.Reader.TryRead(out _));
    }

    /// <summary>Finds and calls the handler the way .NET does.</summary>
    private static void ApplyHotReload()
    {
        var handler = Assert.Single(typeof(Setup).Assembly.GetCustomAttributes<MetadataUpdateHandlerAttribute>()).HandlerType;
        handler.GetMethod("UpdateApplication", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(null, [null]);
    }

    private async Task<WebApplication> StartAppAsync(
        Action<ViteOptions>? configure = null, string environment = "Development", ILoggerProvider? logger = null)
    {
        var app = CreateServer(environment, builder =>
        {
            if (logger is not null)
            {
                builder.Logging.AddProvider(logger);
            }

            builder.AddZtrata(options => options.UseInertia(inertia =>
            {
                inertia.Vite.DevServer = _vite.Urls.Single();
                configure?.Invoke(inertia.Vite);
            }));
        });
        app.UseZtrata();
        await app.StartAsync(Token);
        return app;
    }

    private static WebApplication CreateServer(string environment, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        configure?.Invoke(builder);
        return builder.Build();
    }

    private sealed class WarningProvider : ILoggerProvider, ILogger
    {
        public Channel<string> Messages { get; } = Channel.CreateUnbounded<string>();

        public ILogger CreateLogger(string categoryName) =>
            categoryName == "Ztrata.Inertia.DevServer" ? this : NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Messages.Writer.TryWrite(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }
}
