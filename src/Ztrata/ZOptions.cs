using System.ComponentModel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ztrata.Commands;
using Ztrata.Health;
using Ztrata.Routing;
using Ztrata.Security;

namespace Ztrata;

/// <summary>Turns on features of Ztrata. Packages add their own with extension methods, such as <c>UseInertia()</c>.</summary>
public class ZOptions
{
    private readonly List<Action<IApplicationBuilder>> _middleware;

    internal ZOptions(IServiceCollection services)
    {
        Services = services;
        _middleware = [];
    }

    /// <summary>For a feature that has more to set up. Whatever is added to either one counts for both.</summary>
    private protected ZOptions(ZOptions options)
    {
        Services = options.Services;
        _middleware = options._middleware;
    }

    /// <summary>Where a feature registers its services.</summary>
    public IServiceCollection Services { get; }

    /// <summary>Adds middleware that <c>UseZtrata()</c> puts in front of the app's routes.</summary>
    public void AddMiddleware(Action<IApplicationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _middleware.Add(configure);
    }

    /// <summary>Adds the middleware once, even if several projects in the app call <c>UseZtrata()</c>.</summary>
    internal void Apply(IApplicationBuilder app)
    {
        foreach (var configure in _middleware)
        {
            configure(app);
        }

        _middleware.Clear();
    }
}

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class Setup
{
    public static void Add(WebApplicationBuilder builder, Action<ZOptions>? configure)
    {
        AppCommandRunner.AddIfRequested(builder);
        builder.Services.TryAddSingleton<RouteUpdates>();
        if (configure is not null)
        {
            var options = new ZOptions(builder.Services);
            configure(options);
            builder.Services.AddSingleton(options);
        }
    }

    public static void Use(WebApplication app)
    {
        AppCommandRunner.ThrowIfReplaced(app.Services);
        CsrfMiddleware.AddTo(app);
        foreach (var options in app.Services.GetServices<ZOptions>())
        {
            options.Apply(app);
        }

        HealthUrl.MapAll(app);
    }

    public static void MapRoutes(WebApplication app, Action<IEndpointRouteBuilder> map) => RouteDataSource.Add(app, map);
}
