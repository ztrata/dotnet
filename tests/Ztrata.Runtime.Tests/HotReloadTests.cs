using System.Net;
using System.Reflection;
using System.Reflection.Metadata;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace Ztrata.Runtime.Tests;

/// <summary>Hot reload affects every app in the process, so no other tests run at the same time.</summary>
[CollectionDefinition(nameof(HotReloadTests), DisableParallelization = true)]
[Collection(nameof(HotReloadTests))]
public sealed class HotReloadTests : IAsyncLifetime
{
    private readonly WebApplication _app = CreateApp();
    private Action<IEndpointRouteBuilder> _map = static routes => routes.MapGet("/", static () => "home");
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Setup.MapRoutes(_app, routes => _map(routes));
        _app.MapGet("/other", static () => "other");
        await _app.StartAsync(Token);
        _client = _app.GetTestClient();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    [Fact]
    public async Task Renamed_Routes_Move_To_Their_New_Url()
    {
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync("/"));
        Assert.Equal(HttpStatusCode.NotFound, await GetStatusAsync("/hello"));

        ApplyHotReload(static routes => routes.MapGet("/hello", static () => "home"));

        Assert.Equal(HttpStatusCode.NotFound, await GetStatusAsync("/"));
        Assert.Equal("home", await _client.GetStringAsync("/hello", Token));

        ApplyHotReload(static routes => routes.MapGet("/", static () => "home"));

        Assert.Equal("home", await _client.GetStringAsync("/", Token));
        Assert.Equal(HttpStatusCode.NotFound, await GetStatusAsync("/hello"));
    }

    [Fact]
    public async Task Other_Endpoints_Of_The_App_Are_Kept()
    {
        ApplyHotReload(static routes => routes.MapGet("/hello", static () => "home"));

        Assert.Equal("other", await _client.GetStringAsync("/other", Token));
    }

    [Fact]
    public async Task Routes_That_Can_Not_Be_Mapped_Leave_The_Old_Ones()
    {
        ApplyHotReload(static _ => throw new InvalidOperationException("Not a valid route."));

        Assert.Equal("home", await _client.GetStringAsync("/", Token));
    }

    [Fact]
    public async Task Disposed_Apps_Are_Not_Updated()
    {
        await _app.DisposeAsync();
        var isMapped = false;

        ApplyHotReload(_ => isMapped = true);

        Assert.False(isMapped);
    }

    private async Task<HttpStatusCode> GetStatusAsync(string url) => (await _client.GetAsync(url, Token)).StatusCode;

    /// <summary>Finds and calls the handler the way .NET does.</summary>
    private void ApplyHotReload(Action<IEndpointRouteBuilder> map)
    {
        _map = map;
        var handler = Assert.Single(typeof(Setup).Assembly.GetCustomAttributes<MetadataUpdateHandlerAttribute>()).HandlerType;
        handler.GetMethod("UpdateApplication", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(null, [null]);
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        Setup.Add(builder, configure: null);
        return builder.Build();
    }
}
