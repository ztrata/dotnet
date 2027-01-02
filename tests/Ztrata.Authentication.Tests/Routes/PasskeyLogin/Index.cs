using System.Text.Json;

namespace Ztrata.Authentication.Tests.Routes.PasskeyLogin;

public record PasskeyCredentials(JsonElement Credential, bool Remember);

public static class Index
{
    public static Task<AuthResult> Post(PasskeyCredentials body, IPasskeys<User> passkeys) =>
        passkeys.SignInAsync(body.Credential, body.Remember);

    public static Task<AuthResult> Put(PasskeyCredentials body, [CurrentUser] User user, IPasskeys<User> passkeys) =>
        passkeys.ConfirmLoginAsync(user, body.Credential);
}
