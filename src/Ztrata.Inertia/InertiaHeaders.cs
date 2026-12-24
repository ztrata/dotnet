using Microsoft.AspNetCore.Http;

namespace Ztrata.Inertia;

internal static class InertiaHeaders
{
    public const string Inertia = "X-Inertia";
    public const string Version = "X-Inertia-Version";
    public const string Location = "X-Inertia-Location";
    public const string Redirect = "X-Inertia-Redirect";
    public const string ErrorBag = "X-Inertia-Error-Bag";
    public const string PartialComponent = "X-Inertia-Partial-Component";
    public const string PartialData = "X-Inertia-Partial-Data";
    public const string PartialExcept = "X-Inertia-Partial-Except";

    public static bool IsInertia(this HttpRequest request) => request.Headers.ContainsKey(Inertia);

    /// <summary>Whether the page is only loaded in case the user goes there.</summary>
    public static bool IsPrefetch(this HttpRequest request) =>
        string.Equals(request.Headers["Purpose"], "prefetch", StringComparison.OrdinalIgnoreCase);
}
