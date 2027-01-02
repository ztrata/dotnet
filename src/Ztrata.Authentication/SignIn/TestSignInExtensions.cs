using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Authentication.Testing;

public static class TestSignInExtensions
{
    /// <summary>
    /// Signs a user in for a test, without a password. The client sends the user's cookie with every request from then on,
    /// so use another client for a user who signs out.
    /// </summary>
    /// <param name="services">The services of the app, such as <c>factory.Services</c>.</param>
    /// <param name="user">A user that is saved.</param>
    public static async Task SignInAsync<TUser>(this HttpClient client, IServiceProvider services, TUser user)
        where TUser : class
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(user);

        await using var scope = services.CreateAsyncScope();
        var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<TUser>>().CreateAsync(user);
        var cookie = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(AuthCookie.Scheme);

        var now = (cookie.TimeProvider ?? TimeProvider.System).GetUtcNow();
        var properties = new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = now + cookie.ExpireTimeSpan };
        AuthCookie.SetLoginTime(properties, now);
        var ticket = new AuthenticationTicket(principal, properties, AuthCookie.Scheme);

        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", $"{cookie.Cookie.Name}={cookie.TicketDataFormat.Protect(ticket)}");
    }
}
