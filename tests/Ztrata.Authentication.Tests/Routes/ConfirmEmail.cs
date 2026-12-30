namespace Ztrata.Authentication.Tests.Routes;

public record EmailConfirmation(string Token);

public static class ConfirmEmail
{
    public static Task<AuthResult> Post(EmailConfirmation body, IAccountLinks<User> links) => links.ConfirmEmailAsync(body.Token);
}
