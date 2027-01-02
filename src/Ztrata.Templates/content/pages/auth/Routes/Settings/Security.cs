using ZtrataApp.Data;
using Ztrata.Authentication;
using Ztrata.Inertia;

namespace ZtrataApp.Routes.Settings;

[RequireRecentLogin]
public static class Security
{
  public static async Task<InertiaResult> Get(
    [CurrentUser] User user, IPasskeys<User> passkeys, ITwoFactors<User> factors, string? status) =>
    Inertia.Render("settings/security", new
    {
      Passkeys = await passkeys.ListAsync(user),
      TwoFactorEnabled = await factors.IsEnabledAsync(user),
      Status = status,
    });
}
