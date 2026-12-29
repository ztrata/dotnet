using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ztrata.Security;

/// <summary>
/// Refuses requests that another site made the browser send, going by the headers that browsers add and scripts can't change.
/// ASP.NET Core 11 has a similar check, but it leaves it to code that reads forms to refuse the request, so it doesn't cover JSON.
/// </summary>
internal sealed partial class CsrfMiddleware(
    RequestDelegate next, IOptions<CsrfOptions> options, IHostEnvironment environment, ILogger<CsrfMiddleware> logger)
{
    private const string AddedKey = "Ztrata.CsrfMiddleware";

    private readonly CsrfOptions _options = options.Value;

    /// <summary>Adds the middleware once, even if several projects in the app call <c>UseZtrata()</c>.</summary>
    public static void AddTo(IApplicationBuilder app)
    {
        if (app.Properties.TryAdd(AddedKey, true))
        {
            app.UseMiddleware<CsrfMiddleware>();
        }
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (IsSafe(request.Method)
            || IsFromThisSite(request)
            || HasOwnCredentials(request)
            || context.GetEndpoint()?.Metadata.GetMetadata<AllowCrossSiteAttribute>() is not null
            || !await IsEnabledAsync(context))
        {
            await next(context);
            return;
        }

        LogRefused(logger, request.Method, request.Path, request.Headers.Origin.ToString());
        await Results.Problem(
            environment.IsDevelopment() ? Explain(request) : "The request came from another site.",
            statusCode: StatusCodes.Status403Forbidden).ExecuteAsync(context);
    }

    private static bool IsSafe(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method)
        || string.Equals(method, "QUERY", StringComparison.OrdinalIgnoreCase);

    private bool IsFromThisSite(HttpRequest request)
    {
        // "none" is a request that the user started, and not a page.
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site is "same-origin" or "none")
        {
            return true;
        }

        var origin = request.Headers.Origin.ToString();
        if (origin.Length > 0 && _options.IsTrusted(origin))
        {
            return true;
        }

        // Older browsers, and pages without HTTPS, only send the origin. Clients that aren't browsers send neither header.
        return site.Length == 0
            && (origin.Length == 0
                || IsAppOrigin(origin, request));
    }

    /// <summary>Compares them as URLs, as a proxy can add the default port to the host, which browsers leave out.</summary>
    private static bool IsAppOrigin(string origin, HttpRequest request) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var from)
        && Uri.TryCreate(GetOrigin(request), UriKind.Absolute, out var app)
        && Uri.Compare(from, app, UriComponents.SchemeAndServer, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) == 0;

    private static string GetOrigin(HttpRequest request) => $"{request.Scheme}://{request.Host.ToUriComponent()}";

    /// <summary>
    /// Whether the request has a token that its sender must have added, such as a bearer token. Browsers can add the
    /// credentials of the other schemes by themselves, just like cookies. A token doesn't count if there are cookies as well,
    /// as the app may sign the user in with those instead.
    /// </summary>
    private static bool HasOwnCredentials(HttpRequest request)
    {
        if (request.Headers.Cookie.Count > 0)
        {
            return false;
        }

        var header = request.Headers.Authorization.ToString().AsSpan().Trim();
        var end = header.IndexOf(' ');
        var scheme = end < 0 ? header : header[..end];
        return !scheme.IsEmpty
            && !scheme.Equals("Basic", StringComparison.OrdinalIgnoreCase)
            && !scheme.Equals("Digest", StringComparison.OrdinalIgnoreCase)
            && !scheme.Equals("Negotiate", StringComparison.OrdinalIgnoreCase)
            && !scheme.Equals("NTLM", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Looks at the schemes for each request, as they can be added while the app runs.</summary>
    private async ValueTask<bool> IsEnabledAsync(HttpContext context) =>
        _options.IsRequested
        || (context.RequestServices.GetService<IAuthenticationSchemeProvider>() is { } schemes
            && (await schemes.GetAllSchemesAsync()).Any(static scheme =>
                typeof(CookieAuthenticationHandler).IsAssignableFrom(scheme.HandlerType)));

    /// <summary>Says why the request was refused, and what to do if it shouldn't have been.</summary>
    private static string Explain(HttpRequest request)
    {
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        var origin = request.Headers.Origin.ToString();
        var reason = site.Length > 0
            ? $"The browser says that it came from another site (Sec-Fetch-Site: {site}, Origin: {(origin.Length > 0 ? origin : "none")})."
            : $"It came from {origin}, but this app is at {GetOrigin(request)}. If those should be the same, the app may be behind a proxy, " +
              "and needs to use its forwarded headers.";
        return $"The request was refused to protect the user from cross-site request forgery. {reason} " +
            "To accept requests from any site, such as for a webhook, add [AllowCrossSite] to the route. " +
            "To trust one site, use options.UseCsrfProtection(csrf => csrf.Trust(\"https://...\")).";
    }

    [LoggerMessage(LogLevel.Information, "Refused {Method} {Path}, as it came from another site. Its origin was '{Origin}'.")]
    private static partial void LogRefused(ILogger logger, string method, PathString path, string origin);
}
