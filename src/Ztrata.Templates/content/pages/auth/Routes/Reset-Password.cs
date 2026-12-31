using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class ResetPassword
{
    public static InertiaResult Get(string? token) => Inertia.Render("auth/reset-password", new { Token = token });

    public static async Task<IResult> Post(PasswordReset body, IAccountLinks<User> links)
    {
        var result = await links.ResetPasswordAsync(body.Token, body.Password);
        return result.Succeeded ? TypedResults.Redirect("/login?status=password-reset") : result;
    }

    public sealed record PasswordReset([Required] string Token, [Required] string Password);
}
