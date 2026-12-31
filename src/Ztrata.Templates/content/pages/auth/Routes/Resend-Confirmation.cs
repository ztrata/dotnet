using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class ResendConfirmation
{
    [Authorize]
    public static async Task<IResult> Post([CurrentUser] User user, IAccountLinks<User> links)
    {
        var result = await links.SendEmailConfirmationAsync(user);
        return result.Succeeded ? TypedResults.Redirect("/confirm-email?sent=true") : result;
    }
}
