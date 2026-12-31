using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Ztrata.Authentication;
using ZtrataApp.Data;

namespace ZtrataApp.Routes.Profile;

[Authorize]
public static class Email
{
    public static async Task<IResult> Put(EmailChange body, [CurrentUser] User user, IAccountLinks<User> links)
    {
        if (string.Equals(user.Email, body.Email, StringComparison.Ordinal))
        {
            return TypedResults.Redirect("/profile");
        }

        var result = await links.SendEmailChangeAsync(user, body.Email, body.CurrentPassword);
        return result.Succeeded ? TypedResults.Redirect("/profile?status=email-change-sent") : result;
    }

    public sealed record EmailChange(
        [Required, EmailAddress, MaxLength(256)] string Email,
        [Required] string CurrentPassword);
}
