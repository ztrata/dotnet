using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Health;

/// <summary>A URL for one health check, which <c>UseZtrata()</c> maps.</summary>
internal sealed class HealthUrl(string url, string check)
{
    private bool _isMapped;

    public static void Add(IServiceCollection services, string url, string check)
    {
        if (!url.StartsWith('/'))
        {
            throw new ArgumentException($"The URL of a health check must start with '/', but it is '{url}'.", nameof(url));
        }

        services.AddSingleton(new HealthUrl(url, check));
    }

    /// <summary>Maps each URL once, even if several projects in the app call <c>UseZtrata()</c>.</summary>
    public static void MapAll(IEndpointRouteBuilder app)
    {
        var urls = app.ServiceProvider.GetServices<HealthUrl>().ToArray();
        foreach (var item in urls.Where(static item => !item._isMapped))
        {
            if (urls.Any(other => other != item && other.Matches(item.Url)))
            {
                throw new InvalidOperationException($"More than one health check has the URL '{item.Url}'. Give each its own.");
            }

            item._isMapped = true;
            Map(app, item.Url, name => string.Equals(name, item.Check, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>Otherwise, every request to the URL would fail because two endpoints match it.</summary>
    public static void ThrowIfTaken(IServiceProvider services, IEnumerable<Endpoint> routes)
    {
        var urls = services.GetServices<HealthUrl>().ToArray();
        foreach (var route in routes.OfType<RouteEndpoint>())
        {
            if (route.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(HttpMethods.Get) != false
                && urls.FirstOrDefault(item => item.Matches(route.RoutePattern.RawText ?? "")) is { } taken)
            {
                throw new InvalidOperationException(
                    $"The health check '{taken.Check}' has the URL '{taken.Url}', but a file in the Routes folder does too. Change or remove one of them.");
            }
        }
    }

    /// <param name="includes">Whether to run the health check with this name.</param>
    public static IEndpointConventionBuilder Map(IEndpointRouteBuilder app, string pattern, Func<string, bool> includes) =>
        app.MapHealthChecks(pattern, new HealthCheckOptions { Predicate = check => includes(check.Name) })
            .WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]));

    private string Url => url;

    private string Check => check;

    private bool Matches(string other) => string.Equals(url.Trim('/'), other.Trim('/'), StringComparison.OrdinalIgnoreCase);
}
