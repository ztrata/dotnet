using System.Text.Json;
using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Passkeys;

public static class Login
{
  public static async Task<IResult> Post(PasskeyLogin body, IPasskeys<User> passkeys)
  {
    var result = await passkeys.SignInAsync(body.Credential);
    return result.Succeeded ? TypedResults.Ok(new { Redirect = "/settings/general" }) : result;
  }

  public sealed record PasskeyLogin(JsonElement Credential);
}
