using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ztrata.Inertia;

public static class InertiaExtensions
{
    /// <summary>Registers what <see cref="Inertia"/> needs. Also call <see cref="UseZtrataInertia"/>.</summary>
    public static IServiceCollection AddZtrataInertia(this IServiceCollection services, Action<InertiaOptions>? configure = null)
    {
        services.AddDataProtection();
        services.TryAddSingleton<Vite>();
        services.TryAddSingleton<ErrorCookie>();
        services.Configure(configure ?? (static _ => { }));
        return services;
    }

    /// <summary>Handles Inertia's requests. Call it before <c>UseZtrata()</c>.</summary>
    public static IApplicationBuilder UseZtrataInertia(this IApplicationBuilder app)
    {
        if (app.ApplicationServices.GetService<Vite>() is null)
        {
            throw new InvalidOperationException("Call builder.Services.AddZtrataInertia() before app.UseZtrataInertia().");
        }

        return app.UseMiddleware<InertiaMiddleware>();
    }
}
