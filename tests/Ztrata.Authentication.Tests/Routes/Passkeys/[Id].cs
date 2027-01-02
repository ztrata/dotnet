namespace Ztrata.Authentication.Tests.Routes.Passkeys;

public record PasskeyName(string Name);

public static class ById
{
    public static Task<AuthResult> Put(int id, PasskeyName body, [CurrentUser] User user, IPasskeys<User> passkeys) =>
        passkeys.RenameAsync(user, id, body.Name);

    public static Task<AuthResult> Delete(int id, [CurrentUser] User user, IPasskeys<User> passkeys) => passkeys.RemoveAsync(user, id);
}
