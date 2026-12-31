using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class Login
{
    public static InertiaResult Get(string? status) => Inertia.Render("auth/login", new { Status = status });

    public static async Task<IResult> Post(Credentials body, IAuthenticator<User> auth)
    {
        var result = await auth.SignInAsync(body.Email, body.Password, body.Remember);
        return result.Succeeded ? TypedResults.Redirect("/profile") : result;
    }

    public sealed record Credentials(
        [Required, EmailAddress, MaxLength(256)] string Email,
        [Required] string Password,
        bool Remember);
}
