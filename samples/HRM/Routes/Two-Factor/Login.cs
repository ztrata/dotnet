using System.ComponentModel.DataAnnotations;
using HRM.Models;
using Ztrata.Authentication;
using Ztrata.Inertia;

namespace HRM.Routes.TwoFactor;

public static class Login
{
  public static async Task<IResult> Get(IAuthenticator<User> auth) =>
    await auth.HasPendingTwoFactorAsync() ? Inertia.Render("auth/two-factor-challenge") : Expired();

  public static async Task<IResult> Post(Challenge body, IAuthenticator<User> auth)
  {
    var result = await auth.CompleteTwoFactorAsync(body.Code, body.RecoveryCode);
    if (result is null)
    {
      return Expired();
    }

    return result.Succeeded ? TypedResults.Redirect("/settings/general") : result;
  }

  private static IResult Expired() => TypedResults.Redirect("/login?status=two-factor-expired");

  public sealed record Challenge([MaxLength(6)] string? Code, [MaxLength(32)] string? RecoveryCode);
}
