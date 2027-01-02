namespace Ztrata.Authentication.Tests.Routes;

[RequireRecentLogin]
public static class Security
{
    public static string Get() => "security";

    public static string Put() => "changed";
}
