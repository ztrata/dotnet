using Microsoft.AspNetCore.Authorization;

namespace Ztrata.Authentication.Tests.Routes;

public static class Dashboard
{
    [Authorize]
    public static User Get([CurrentUser] User user) => user;

    [Authorize(Roles = "admin")]
    public static void Delete()
    {
    }
}
