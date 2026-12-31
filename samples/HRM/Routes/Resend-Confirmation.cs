using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using HRM.Data;

namespace HRM.Routes;

public static class ResendConfirmation
{
    [Authorize]
    public static async Task<IResult> Post([CurrentUser] User user, IAccountLinks<User> links)
    {
        var result = await links.SendEmailConfirmationAsync(user);
        return result.Succeeded ? TypedResults.Redirect("/confirm-email?sent=true") : result;
    }
}
