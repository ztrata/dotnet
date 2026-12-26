using Ztrata.Inertia;

namespace ZtrataApp.Routes;

public static class HomeIndex
{
    public static InertiaResult Get() => Inertia.Render("home", new { Message = "Hello from Ztrata" });
}
