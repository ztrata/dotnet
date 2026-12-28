using Microsoft.AspNetCore.Antiforgery;

namespace Ztrata.Security;

/// <summary>
/// Lets other sites send requests to a route, such as for a webhook. The route must not trust the user's cookies,
/// as any site can make a browser send them.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowCrossSiteAttribute : Attribute, IAntiforgeryMetadata
{
    /// <summary>Also turns off ASP.NET Core's own check for the route.</summary>
    bool IAntiforgeryMetadata.RequiresValidation => false;
}
