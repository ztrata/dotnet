using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Ztrata.Health;

namespace Ztrata.Routing;

/// <summary>Holds the endpoints of the Routes folder, and maps them again when hot reload changes the app's code.</summary>
internal sealed class RouteDataSource : EndpointDataSource
{
    private readonly IEndpointRouteBuilder _app;
    private readonly Action<IEndpointRouteBuilder> _map;
    private readonly ILogger _logger;
    private readonly Lock _lock = new();
    private volatile IReadOnlyList<Endpoint> _endpoints;
    private volatile CancellationTokenSource _changed = new();

    private RouteDataSource(IEndpointRouteBuilder app, Action<IEndpointRouteBuilder> map)
    {
        (_app, _map) = (app, map);
        _logger = app.ServiceProvider.GetRequiredService<ILogger<RouteDataSource>>();
        _endpoints = Build();
    }

    public override IReadOnlyList<Endpoint> Endpoints => _endpoints;

    public static void Add(IEndpointRouteBuilder app, Action<IEndpointRouteBuilder> map)
    {
        var source = new RouteDataSource(app, map);
        app.DataSources.Add(source);
        app.ServiceProvider.GetService<RouteUpdates>()?.Add(source.Update);
    }

    public override IChangeToken GetChangeToken() => new CancellationChangeToken(_changed.Token);

    private void Update()
    {
        lock (_lock)
        {
            try
            {
                _endpoints = Build();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The routes could not be updated, so the app still has the old ones.");
                return;
            }

            // Whoever is told about the change asks for the next token, so that has to be there already.
            var changed = _changed;
            _changed = new CancellationTokenSource();
            changed.Cancel();
        }
    }

    private Endpoint[] Build()
    {
        var routes = new RouteBuilder(_app);
        _map(routes);
        Endpoint[] endpoints = [.. routes.DataSources.SelectMany(static source => source.Endpoints)];
        HealthUrl.ThrowIfTaken(_app.ServiceProvider, endpoints);
        return endpoints;
    }

    /// <summary>Collects endpoints without adding them to the app.</summary>
    private sealed class RouteBuilder(IEndpointRouteBuilder app) : IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => app.ServiceProvider;

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public IApplicationBuilder CreateApplicationBuilder() => app.CreateApplicationBuilder();
    }
}

/// <summary>Updates the app's routes until its services are disposed. The event is static, so it would otherwise keep the app in memory.</summary>
internal sealed class RouteUpdates : IDisposable
{
    private readonly List<Action> _updates = [];

    public void Add(Action update)
    {
        _updates.Add(update);
        HotReload.Applied += update;
    }

    public void Dispose() => _updates.ForEach(static update => HotReload.Applied -= update);
}
