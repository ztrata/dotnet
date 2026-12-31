using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Ztrata.Authentication;
using Ztrata.Inertia;
using ZtrataApp.Data;

namespace ZtrataApp.Routes.Profile;

[Authorize]
public static class Index
{
    public static InertiaResult Get([CurrentUser] User user, string? status) =>
        Inertia.Render("auth/profile", new { user.Name, user.Email, user.EmailConfirmed, Status = status });

    public static async Task<IResult> Put(ProfileDetails body, [CurrentUser] User user, UserManager<User> users)
    {
        user.Name = body.Name.Trim();
        var result = await users.UpdateAsync(user);
        return TypedResults.Redirect(result.Succeeded ? "/profile?status=profile-updated" : "/profile?status=profile-error");
    }

    public sealed record ProfileDetails([Required, MaxLength(100)] string Name);
}
