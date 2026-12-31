namespace Ztrata.Authentication.Tests.Routes;

public record ForgottenPassword(string Email);

public static class ForgotPassword
{
    public static Task<AuthResult> Post(ForgottenPassword body, IAccountLinks<User> links) => links.SendPasswordResetAsync(body.Email);
}
