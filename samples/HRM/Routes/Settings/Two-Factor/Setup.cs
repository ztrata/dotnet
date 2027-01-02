using HRM.Models;
using Ztrata.Authentication;

namespace HRM.Routes.Settings.TwoFactor;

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
    return TypedResults.Ok(new { Key = key, Uri = $"otpauth://totp/HRM:{account}?secret={key}&issuer=HRM" });
  }
}
