using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Ztrata.Authentication;

/// <summary>Checks when the user last showed who they are, which is in their cookie.</summary>
internal sealed class RecentLoginHandler(IHttpContextAccessor accessor, IOptions<AuthOptions> options, TimeProvider clock)
    : AuthorizationHandler<RequireRecentLoginAttribute>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RequireRecentLoginAttribute requirement)
    {
        if (accessor.HttpContext is not { } http || await http.AuthenticateAsync(AuthCookie.Scheme) is not { Succeeded: true } login)
        {
            return;
        }

        if (AuthCookie.GetLoginTime(login.Properties) is { } time && clock.GetUtcNow() - time < options.Value.RecentLoginsLastFor)
        {
            context.Succeed(requirement);
        }
        else
        {
            AuthCookie.SetNeedsLogin(http);
        }
    }
}
