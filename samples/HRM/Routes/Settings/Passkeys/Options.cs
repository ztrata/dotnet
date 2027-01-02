using HRM.Models;
using Ztrata.Authentication;

namespace HRM.Routes.Settings.Passkeys;

[RequireRecentLogin]
public static class Options
{
  public static Task<PasskeyOptions> Post([CurrentUser] User user, IPasskeys<User> passkeys) =>
    passkeys.GetCreationOptionsAsync(user);
}
