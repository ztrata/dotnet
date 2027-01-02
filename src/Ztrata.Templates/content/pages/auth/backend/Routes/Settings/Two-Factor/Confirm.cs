using System.ComponentModel.DataAnnotations;
using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Settings.TwoFactor;

[RequireRecentLogin]
public static class Confirm
{
  public static async Task<IResult> Post(Confirmation body, [CurrentUser] User user, ITwoFactors<User> factors) =>
    Index.RedirectOnSuccess(await factors.ConfirmAsync(user, body.Code));

  public sealed record Confirmation([Required, MaxLength(6)] string Code);
}
