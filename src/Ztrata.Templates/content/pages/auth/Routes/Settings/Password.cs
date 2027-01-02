using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using ZtrataApp.Data;

namespace ZtrataApp.Routes.Settings;

[Authorize]
public static class Password
{
  public static async Task<IResult> Put(PasswordChange body, [CurrentUser] User user, IAuthenticator<User> auth)
  {
    var result = await auth.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword);
    return result.Succeeded ? TypedResults.Redirect("/settings/security?status=password-changed") : result;
  }

  public sealed record PasswordChange([Required] string CurrentPassword, [Required] string NewPassword);
}
