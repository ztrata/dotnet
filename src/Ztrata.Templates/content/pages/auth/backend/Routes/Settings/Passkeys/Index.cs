using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ZtrataApp.Data;
using Ztrata.Authentication;

namespace ZtrataApp.Routes.Settings.Passkeys;

[RequireRecentLogin]
public static class Index
{
  public static Task<AuthResult> Post(NewPasskey body, [CurrentUser] User user, IPasskeys<User> passkeys) =>
    passkeys.AddAsync(user, body.Credential, body.Name);

  public sealed record NewPasskey([Required, MaxLength(100)] string Name, JsonElement Credential);
}
