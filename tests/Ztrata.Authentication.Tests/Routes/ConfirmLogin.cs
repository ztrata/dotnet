namespace Ztrata.Authentication.Tests.Routes;

public record LoginConfirmation(string Password);

public static class ConfirmLogin
{
    public static Task<AuthResult> Post(LoginConfirmation body, [CurrentUser] User user, IAuthenticator<User> auth) =>
        auth.ConfirmLoginAsync(user, body.Password);
}
