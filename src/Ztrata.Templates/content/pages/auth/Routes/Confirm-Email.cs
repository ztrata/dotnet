using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes;

public static class ConfirmEmail
{
    public static InertiaResult Get(string? token, bool? sent, [CurrentUser] User? user) =>
        Inertia.Render("auth/confirm-email", new { Token = token, Sent = sent == true, CanResend = user is { EmailConfirmed: false } });

    public static async Task<IResult> Post(Confirmation body, IAccountLinks<User> links, [CurrentUser] User? user)
    {
        var result = await links.ConfirmEmailAsync(body.Token);
        return result.Succeeded
            ? TypedResults.Redirect(user is null ? "/login?status=email-confirmed" : "/profile?status=email-confirmed")
            : result;
    }

    public sealed record Confirmation([Required] string Token);
}
