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

    private static readonly object NeedsConfirmation = new();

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
        cookie.Events.OnRedirectToAccessDenied = context => RejectAsync(context, options.ConfirmEmailPath);
    }

    /// <summary>Notes that the request is refused because the user hasn't confirmed their email.</summary>
    public static void SetNeedsConfirmation(HttpContext context) => context.Items[NeedsConfirmation] = true;

    /// <summary>
    /// Keeps a user signed in to this browser after a change that signs them out everywhere. The new cookie is remembered if the
    /// old one was.
    /// </summary>
    public static async Task RefreshAsync<TUser>(HttpContext context, UserManager<TUser> users, IAuthenticator<TUser> authenticator, TUser user)
        where TUser : class
    {
        var current = await context.AuthenticateAsync(Scheme);
        if (current.Succeeded && users.GetUserId(current.Principal) == await users.GetUserIdAsync(user))
        {
            await authenticator.SignInAsync(user, current.Properties.IsPersistent);
        }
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
        if (!IsPage(request))
        {
            response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        }

        // The login page can't send the user back to a form's URL.
        SeeOther(context, context.Options.LoginPath);
        return Task.CompletedTask;
    }

    private static Task RejectAsync(RedirectContext<CookieAuthenticationOptions> context, PathString confirmEmailPath)
    {
        if (context.HttpContext.Items.ContainsKey(NeedsConfirmation) && IsPage(context.Request))
        {
            SeeOther(context, confirmEmailPath);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }

        return Task.CompletedTask;
    }

    private static bool IsPage(HttpRequest request) =>
        request.Headers.ContainsKey("X-Inertia") || request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

    /// <summary>Redirects with a 303. After a 302, browsers could repeat a DELETE at the other page.</summary>
    private static void SeeOther(RedirectContext<CookieAuthenticationOptions> context, PathString path)
    {
        context.Response.StatusCode = StatusCodes.Status303SeeOther;
        context.Response.Headers.Location = (context.Request.PathBase + path).ToString();
    }
}
