using System.Text.Json;

namespace Ztrata.Authentication.Tests.Routes.Passkeys;

public record NewPasskey(string Name, JsonElement Credential);

public static class Index
{
    public static Task<IReadOnlyList<PasskeyDetails>> Get([CurrentUser] User user, IPasskeys<User> passkeys) => passkeys.ListAsync(user);

    public static Task<AuthResult> Post(NewPasskey body, [CurrentUser] User user, IPasskeys<User> passkeys) =>
        passkeys.AddAsync(user, body.Credential, body.Name);
}
