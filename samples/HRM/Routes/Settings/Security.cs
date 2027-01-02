using HRM.Models;
using Ztrata.Authentication;
using Ztrata.Inertia;

namespace HRM.Routes.Settings;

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
