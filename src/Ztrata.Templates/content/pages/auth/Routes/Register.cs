using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class Register
{
    public static InertiaResult Get() => Inertia.Render("auth/register");

    public static async Task<IResult> Post(Registration body, IAuthenticator<User> auth, IAccountLinks<User> links)
    {
        var user = new User { Name = body.Name.Trim(), Email = body.Email };
        var result = await auth.RegisterAsync(user, body.Password);
        if (!result.Succeeded)
        {
            return result;
        }

        await auth.SignInAsync(user);
        var sent = await links.SendEmailConfirmationAsync(user);
        return TypedResults.Redirect(sent.Succeeded ? "/confirm-email?sent=true" : "/confirm-email");
    }

    public sealed record Registration(
        [Required, MaxLength(100)] string Name,
        [Required, EmailAddress, MaxLength(256)] string Email,
        [Required] string Password);
}
