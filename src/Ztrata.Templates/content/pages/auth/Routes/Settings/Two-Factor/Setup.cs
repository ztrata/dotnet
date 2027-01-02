using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Settings.TwoFactor;

[RequireRecentLogin]
public static class Setup
{
  public static async Task<IResult> Get([CurrentUser] User user, ITwoFactors<User> factors)
  {
    if (await factors.GetSetupKeyAsync(user) is not { } key)
    {
      return TypedResults.NotFound();
    }

    var account = Uri.EscapeDataString(user.Email);
    var issuer = Uri.EscapeDataString("ZtrataApp");
    return TypedResults.Ok(new { Key = key, Uri = $"otpauth://totp/{issuer}:{account}?secret={key}&issuer={issuer}" });
  }
}
