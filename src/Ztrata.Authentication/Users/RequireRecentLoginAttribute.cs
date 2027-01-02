using Microsoft.AspNetCore.Authorization;

namespace Ztrata.Authentication;

/// <summary>
/// Put this on a route to only let in users who have signed in recently, such as for changing how they sign in. Others are sent to
/// <see cref="AuthOptions.ConfirmLoginPath"/> if they open a page, and get a 403 otherwise. It includes <c>[Authorize]</c>, so users
/// also have to be signed in.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireRecentLoginAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}
