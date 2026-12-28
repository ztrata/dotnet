using Microsoft.Extensions.DependencyInjection;
using Ztrata;
using Ztrata.Security;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class CsrfExtensions
{
    /// <summary>
    /// Refuses requests from other sites that could change something. This is already on for apps that sign users in with
    /// ASP.NET Core's cookies, so it is only needed to trust another site, or for apps that read cookies in their own way.
    /// </summary>
    public static ZOptions UseCsrfProtection(this ZOptions options, Action<CsrfOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Services.AddOptions<CsrfOptions>().Configure(csrf =>
        {
            csrf.IsRequested = true;
            configure?.Invoke(csrf);
        });
        return options;
    }
}
