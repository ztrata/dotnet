using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Settings.TwoFactor;

[RequireRecentLogin]
public static class Index
{
  public static async Task<IResult> Post([CurrentUser] User user, ITwoFactors<User> factors) =>
    RedirectOnSuccess(await factors.BeginSetupAsync(user));

  public static async Task<IResult> Delete([CurrentUser] User user, ITwoFactors<User> factors) =>
    RedirectOnSuccess(await factors.DisableAsync(user));

  internal static IResult RedirectOnSuccess(AuthResult result) =>
    result.Succeeded ? TypedResults.Redirect("/settings/security") : result;
}
