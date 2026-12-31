using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using HRM.Data;

namespace HRM.Routes;

public static class Logout
{
    [Authorize]
    public static async Task<IResult> Post(IAuthenticator<User> auth)
    {
        await auth.SignOutAsync();
        return TypedResults.Redirect("/");
    }
}
