namespace Ztrata.Authentication.Tests.Routes;

public static class Me
{
    public static string Get([CurrentUser] User? user) => user?.Email ?? "nobody";
}
