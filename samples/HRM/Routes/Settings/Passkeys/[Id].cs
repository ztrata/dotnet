using HRM.Models;
using Ztrata.Authentication;

namespace HRM.Routes.Settings.Passkeys;

[RequireRecentLogin]
public static class ById
{
  public static async Task<IResult> Delete(int id, [CurrentUser] User user, IPasskeys<User> passkeys)
  {
    var result = await passkeys.RemoveAsync(user, id);
    return result.Succeeded ? TypedResults.Redirect("/settings/security?status=passkey-removed") : result;
  }
}
