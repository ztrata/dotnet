using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ztrata;
using Ztrata.Inertia;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class InertiaExtensions
{
    /// <summary>Lets routes respond with pages, using <see cref="Inertia.Render"/>, and serves the files in <c>wwwroot</c>.</summary>
    public static ZOptions UseInertia(this ZOptions options, Action<InertiaOptions>? configure = null)
    {
        var services = options.Services;
        if (configure is not null)
        {
            services.Configure(configure);
        }

        if (services.All(static service => service.ServiceType != typeof(Vite)))
        {
            services.AddDataProtection();
            services.TryAddSingleton<Vite>();
            services.TryAddSingleton<DevServer>();
            services.AddHostedService(static provider => provider.GetRequiredService<DevServer>());
            services.TryAddSingleton<ErrorCookie>();
            options.AddMiddleware(static app => app.UseStaticFiles().UseMiddleware<InertiaMiddleware>());
        }

        return options;
    }
}
