using System.ComponentModel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Ztrata.Routing;

namespace Ztrata.Health;

/// <summary>Used by the code Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class HealthRegistration
{
    public static void AddCheck<TCheck>(IServiceCollection services, HealthCheckAttribute check)
        where TCheck : class, IHealthCheck =>
        services.AddHealthChecks().AddCheck<TCheck>(check.Name, check.FailureStatus, check.Tags);

    /// <summary>Lets health routes work in an app that has no health checks yet.</summary>
    public static void AddRoutes(IServiceCollection services) => services.AddHealthChecks();

    public static IEndpointConventionBuilder MapRoute(IEndpointRouteBuilder app, string pattern, string file, HealthChecksAttribute route)
    {
        var known = app.ServiceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations
            .Select(static registration => registration.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // ASP.NET Core reports that all is well if no check matches, so a typo would hide every problem.
        if (route.Checks.Concat(route.Except).FirstOrDefault(name => !known.Contains(name)) is { } unknown)
        {
            var others = known.Count == 0 ? "The app has no health checks." : $"The app has: {string.Join(", ", known.Order(StringComparer.Ordinal))}.";
            throw new InvalidOperationException($"'{file}' has a [HealthChecks] for '{unknown}', but there is no health check with that name. {others}");
        }

        var checks = route.Checks.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var except = route.Except.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var endpoint = HealthUrl.Map(app, pattern, name => (checks.Count == 0 || checks.Contains(name)) && !except.Contains(name));
        endpoint.Add(builder =>
        {
            var next = builder.RequestDelegate!;
            builder.RequestDelegate = context =>
            {
                RouteBinding.TraceFile(context, file);
                return next(context);
            };
        });
        return endpoint;
    }
}
