using Ztrata.Security;

namespace Ztrata.Runtime.Tests.Routes.Transfers;

public static class Webhook
{
    [AllowCrossSite]
    public static string Post() => "changed";

    public static string Put() => "changed";
}
