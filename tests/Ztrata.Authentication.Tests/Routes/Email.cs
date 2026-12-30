namespace Ztrata.Authentication.Tests.Routes;

public record EmailChange(string Email, string Password);

public static class Email
{
    /// <summary>Sends the link to confirm the current email.</summary>
    public static Task<AuthResult> Post([CurrentUser] User user, IAccountLinks<User> links) => links.SendEmailConfirmationAsync(user);

    public static Task<AuthResult> Put(EmailChange body, [CurrentUser] User user, IAccountLinks<User> links) =>
        links.SendEmailChangeAsync(user, body.Email, body.Password);
}
