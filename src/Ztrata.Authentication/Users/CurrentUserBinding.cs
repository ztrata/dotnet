using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Authentication;

/// <summary>Used by the endpoints Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class CurrentUserBinding
{
    public static async Task<TUser?> FindAsync<TUser>(HttpContext context)
        where TUser : class
    {
        var users = context.RequestServices.GetService<UserManager<TUser>>() ?? throw new InvalidOperationException(
            $"Users can't sign in yet. Turn it on in Program.cs, with options.UseAuthentication<{typeof(TUser).Name}>() in AddZtrata.");

        // Another way to sign in can have keys that mean something else, such as those of an API's own users.
        var identity = context.User.Identities.FirstOrDefault(static identity =>
            identity is { IsAuthenticated: true, AuthenticationType: AuthCookie.Scheme });

        // Checking the cookie has already loaded the user, so this doesn't run another query.
        return identity is null ? null : await users.GetUserAsync(new ClaimsPrincipal(identity));
    }

    public static Task RejectAsync(HttpContext context) => context.ChallengeAsync(AuthCookie.Scheme);
}
