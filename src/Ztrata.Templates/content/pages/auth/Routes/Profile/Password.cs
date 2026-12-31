using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using ZtrataApp.Data;

namespace ZtrataApp.Routes.Profile;

[Authorize]
public static class Password
{
    public static async Task<IResult> Put(PasswordChange body, [CurrentUser] User user, IAuthenticator<User> auth)
    {
        var result = await auth.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword);
        return result.Succeeded ? TypedResults.Redirect("/profile?status=password-changed") : result;
    }

    public sealed record PasswordChange([Required] string CurrentPassword, [Required] string NewPassword);
}
