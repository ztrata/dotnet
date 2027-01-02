using System.ComponentModel.DataAnnotations;
using ZtrataApp.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Ztrata.Authentication;
using Ztrata.Inertia;

namespace ZtrataApp.Routes;

[Authorize]
public static class ConfirmPassword
{
  public static async Task<InertiaResult> Get(string? returnUrl, [CurrentUser] User user, IPasskeys<User> passkeys) =>
    Inertia.Render("auth/confirm-password", new
    {
      ReturnUrl = GetReturnUrl(returnUrl),
      HasPasskeys = (await passkeys.ListAsync(user)).Count > 0,
    });

  public static async Task<IResult> Post(LoginConfirmation body, [CurrentUser] User user, IAuthenticator<User> auth)
  {
    var result = await auth.ConfirmLoginAsync(user, body.Password);
    return result.Succeeded ? TypedResults.LocalRedirect(GetReturnUrl(body.ReturnUrl)) : result;
  }

  /// <summary>Only returns to this app, as anyone can make a link with another address in it.</summary>
  internal static string GetReturnUrl(string? url) =>
    url is not null && RedirectHttpResult.IsLocalUrl(url) && url.StartsWith('/') ? url : "/settings/security";

  public sealed record LoginConfirmation([Required] string Password, string? ReturnUrl);
}
