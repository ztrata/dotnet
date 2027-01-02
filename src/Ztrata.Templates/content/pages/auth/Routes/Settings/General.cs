using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes.Settings;

[Authorize]
public static class General
{
  public static InertiaResult Get([CurrentUser] User user, string? status) =>
    Inertia.Render("settings/general", new { user.Name, user.Email, user.EmailConfirmed, Status = status });

  public static async Task<IResult> Put(ProfileDetails body, [CurrentUser] User user, UserManager<User> users)
  {
    user.Name = body.Name.Trim();
    var result = await users.UpdateAsync(user);
    return TypedResults.Redirect(result.Succeeded ? "/settings/general?status=details-updated" : "/settings/general?status=details-error");
  }

  public static async Task<IResult> Delete([FromBody] AccountDeletion body, [CurrentUser] User user, IAuthenticator<User> auth, UserManager<User> users)
  {
    var confirmation = await auth.ConfirmLoginAsync(user, body.Password);
    if (!confirmation.Succeeded)
    {
      return confirmation;
    }

    var result = await users.DeleteAsync(user);
    if (!result.Succeeded)
    {
      return TypedResults.Redirect("/settings/general?status=account-delete-error");
    }

    await auth.SignOutAsync();
    return TypedResults.Redirect("/");
  }

  public sealed record ProfileDetails([Required, MaxLength(100)] string Name);
  public sealed record AccountDeletion([Required] string Password);
}
