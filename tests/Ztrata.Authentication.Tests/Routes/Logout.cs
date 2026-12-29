namespace Ztrata.Authentication.Tests.Routes;

public static class Logout
{
    public static Task Post(IAuth<User> auth) => auth.SignOutAsync();
}
