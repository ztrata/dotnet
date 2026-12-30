namespace Ztrata.Authentication.Tests.Routes;

public record PasswordChange(string Current, string New);

public static class Password
{
    // Without [Authorize], so [CurrentUser] has to refuse the request itself.
    public static Task<AuthResult> Put(PasswordChange body, [CurrentUser] User user, IAuthenticator<User> auth) =>
        auth.ChangePasswordAsync(user, body.Current, body.New);
}
