using Microsoft.AspNetCore.Http;

namespace Ztrata.Authentication.Tests.Routes;

public record Credentials(string Email, string Password, bool Remember);

public static class Login
{
    public static async Task<IResult> Post(Credentials body, IAuthenticator<User> auth)
    {
        var result = await auth.SignInAsync(body.Email, body.Password, body.Remember);
        if (result.RequiresTwoFactor)
        {
            return TypedResults.StatusCode(StatusCodes.Status202Accepted);
        }

        return result.Succeeded ? TypedResults.Ok() : result;
    }
}
