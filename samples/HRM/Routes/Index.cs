using Ztrata.Inertia;

namespace HRM.Routes;

public static class HomeIndex
{
    public static InertiaResult Get(HttpContext context) =>
        Inertia.Render("auth/welcome", new { SignedIn = context.User.Identity?.IsAuthenticated == true });
}
