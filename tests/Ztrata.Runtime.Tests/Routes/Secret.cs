using Microsoft.AspNetCore.Authorization;

namespace Ztrata.Runtime.Tests.Routes;

[Authorize]
public static class Secret
{
    public static string Get() => "secret";

    [AllowAnonymous]
    public static string Post() => "open";
}
