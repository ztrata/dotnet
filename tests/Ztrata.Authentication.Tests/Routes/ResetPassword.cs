namespace Ztrata.Authentication.Tests.Routes;

public record PasswordReset(string Token, string Password);

public static class ResetPassword
{
    public static Task<AuthResult> Post(PasswordReset body, IAccountLinks<User> links) => links.ResetPasswordAsync(body.Token, body.Password);
}
