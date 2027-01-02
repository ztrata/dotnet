using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Settings.TwoFactor;

[RequireRecentLogin]
public static class RecoveryCodes
{
  public static async Task<IResult> Get([CurrentUser] User user, ITwoFactors<User> factors) =>
    await factors.GetRecoveryCodesAsync(user) is { } codes ? TypedResults.Ok(codes) : TypedResults.NotFound();

  public static async Task<IResult> Post([CurrentUser] User user, ITwoFactors<User> factors) =>
    Index.RedirectOnSuccess(await factors.RegenerateRecoveryCodesAsync(user));
}
