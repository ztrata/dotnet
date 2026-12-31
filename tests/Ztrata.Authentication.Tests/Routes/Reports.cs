namespace Ztrata.Authentication.Tests.Routes;

[RequireConfirmedEmail]
public static class Reports
{
    public static string Get() => "reports";

    public static void Delete()
    {
    }
}
