using Ztrata.Inertia;

namespace ZtrataApp.Routes;

public static class HomeIndex
{
#if (accountAuth)
    public static InertiaResult Get(HttpContext context) =>
        Inertia.Render("welcome", new { SignedIn = context.User.Identity?.IsAuthenticated == true });
#else
    public static InertiaResult Get() => Inertia.Render("home", new { Message = "Hello from Ztrata" });
#endif
}
