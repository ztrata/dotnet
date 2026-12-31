using Microsoft.AspNetCore.Authorization;

namespace Ztrata.Authentication;

/// <summary>
/// Put this on a route to only let in users who have confirmed their email. Others are sent to <see cref="AuthOptions.ConfirmEmailPath"/>
/// if they open a page, and get a 403 otherwise. It includes <c>[Authorize]</c>, so users also have to be signed in.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireConfirmedEmailAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}
