using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace Ztrata.Authentication;

/// <summary>Checks the user, and not the cookie, so that a new or confirmed email counts at once.</summary>
internal sealed class ConfirmedEmailHandler<TUser>(UserManager<TUser> users, IHttpContextAccessor accessor)
    : AuthorizationHandler<RequireConfirmedEmailAttribute>
    where TUser : class
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RequireConfirmedEmailAttribute requirement)
    {
        if (accessor.HttpContext is not { } http || await CurrentUserBinding.FindAsync<TUser>(http) is not { } user)
        {
            return;
        }

        if (await users.IsEmailConfirmedAsync(user))
        {
            context.Succeed(requirement);
        }
        else
        {
            AuthCookie.SetNeedsConfirmation(http);
        }
    }
}
