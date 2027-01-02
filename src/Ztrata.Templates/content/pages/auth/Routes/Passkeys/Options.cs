using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Passkeys;

public static class Options
{
  public static Task<PasskeyOptions> Post([CurrentUser] User? user, IPasskeys<User> passkeys) =>
    passkeys.GetRequestOptionsAsync(user);
}
