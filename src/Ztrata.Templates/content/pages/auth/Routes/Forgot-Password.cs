using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class ForgotPassword
{
    public static InertiaResult Get(bool? sent) => Inertia.Render("auth/forgot-password", new { Sent = sent == true });

    public static async Task<IResult> Post(ResetRequest body, IAccountLinks<User> links)
    {
        var result = await links.SendPasswordResetAsync(body.Email);
        return result.Succeeded ? TypedResults.Redirect("/forgot-password?sent=true") : result;
    }

    public sealed record ResetRequest([Required, EmailAddress, MaxLength(256)] string Email);
}
