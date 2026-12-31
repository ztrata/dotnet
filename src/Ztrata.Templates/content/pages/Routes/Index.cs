using Ztrata.Inertia;

namespace ZtrataApp.Routes;

public static class HomeIndex
{
#if (reactAuth)
    public static InertiaResult Get(HttpContext context) =>
        Inertia.Render("auth/welcome", new { SignedIn = context.User.Identity?.IsAuthenticated == true });
#else
    public static InertiaResult Get() => Inertia.Render("home", new { Message = "Hello from Ztrata" });
#endif
}
