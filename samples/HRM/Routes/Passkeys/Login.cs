using System.Text.Json;
using HRM.Models;
using Ztrata.Authentication;

namespace HRM.Routes.Passkeys;

public static class Login
{
  public static async Task<IResult> Post(PasskeyLogin body, IPasskeys<User> passkeys)
  {
    var result = await passkeys.SignInAsync(body.Credential);
    return result.Succeeded ? TypedResults.Ok(new { Redirect = "/settings/general" }) : result;
  }

  public sealed record PasskeyLogin(JsonElement Credential);
}
