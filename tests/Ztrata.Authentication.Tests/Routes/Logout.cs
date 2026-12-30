namespace Ztrata.Authentication.Tests.Routes;

public static class Logout
{
    public static Task Post(IAuthenticator<User> auth) => auth.SignOutAsync();
}
