using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Ztrata.Authentication;

/// <summary>The cookie that keeps users signed in.</summary>
internal static class AuthCookie
{
    /// <summary>The same as <see cref="IdentityConstants.ApplicationScheme"/>, which isn't a constant.</summary>
    public const string Scheme = "Identity.Application";

    /// <summary>For users who don't want to be remembered. Browsers can keep their cookie for longer than they are open.</summary>
    private static readonly TimeSpan SessionLength = TimeSpan.FromDays(1);

    public static void Configure<TUser>(CookieAuthenticationOptions cookie, AuthOptions options, IHostEnvironment environment)
        where TUser : class
    {
        cookie.LoginPath = options.LoginPath;
        cookie.ExpireTimeSpan = options.RememberFor;
        cookie.SlidingExpiration = true;
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SameSite = SameSiteMode.Lax;

        // Not taken from the request, as the app may not know that it is behind a proxy with HTTPS.
        cookie.Cookie.SecurePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        cookie.Events.OnValidatePrincipal = ValidateAsync<TUser>;
        cookie.Events.OnRedirectToLogin = RedirectToLogin;
        cookie.Events.OnRedirectToAccessDenied = static context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    }

    public static AuthenticationProperties CreateProperties(bool remember, TimeProvider clock) => new()
    {
        IsPersistent = remember,
        ExpiresUtc = remember ? null : clock.GetUtcNow() + SessionLength,
    };

    /// <summary>
    /// Checks the user on every request, unlike Identity, which only does so every 30 minutes. A user who is deleted, or whose
    /// password was changed, is signed out at once.
    /// </summary>
    private static async Task ValidateAsync<TUser>(CookieValidatePrincipalContext context)
        where TUser : class
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<TUser>>();
        if (context.Principal is { } principal
            && await users.GetUserAsync(principal) is { } user
            && principal.FindFirstValue(users.Options.ClaimsIdentity.SecurityStampClaimType) == await users.GetSecurityStampAsync(user))
        {
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(context.Scheme.Name);
    }

    private static Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        var (request, response) = (context.Request, context.Response);
        if (!request.Headers.ContainsKey("X-Inertia")
            && !request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        }

        // The login page can't send the user back to a form's URL. With a 302, browsers could also repeat a DELETE at the login page.
        response.StatusCode = StatusCodes.Status303SeeOther;
        response.Headers.Location = (request.PathBase + context.Options.LoginPath).ToString();
        return Task.CompletedTask;
    }
}
