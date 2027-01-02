using System.Text.Json;
using ZtrataApp.Data;
using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Passkeys;

[Authorize]
public static class Confirm
{
  public static async Task<IResult> Post(PasskeyConfirmation body, [CurrentUser] User user, IPasskeys<User> passkeys)
  {
    var result = await passkeys.ConfirmLoginAsync(user, body.Credential);
    return result.Succeeded ? TypedResults.Ok(new { Redirect = ConfirmPassword.GetReturnUrl(body.ReturnUrl) }) : result;
  }

  public sealed record PasskeyConfirmation(JsonElement Credential, string? ReturnUrl);
}
