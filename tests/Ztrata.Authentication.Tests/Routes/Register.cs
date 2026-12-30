namespace Ztrata.Authentication.Tests.Routes;

public record Registration(string Name, string Email, string Password);

public static class Register
{
    public static async Task<AuthResult> Post(Registration body, IAuthenticator<User> auth)
    {
        var user = new User { Name = body.Name, Email = body.Email };
        var result = await auth.RegisterAsync(user, body.Password);
        if (result.Succeeded)
        {
            await auth.SignInAsync(user);
        }

        return result;
    }
}
