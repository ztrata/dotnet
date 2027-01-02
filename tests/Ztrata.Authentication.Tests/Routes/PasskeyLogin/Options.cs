namespace Ztrata.Authentication.Tests.Routes.PasskeyLogin;

public static class Options
{
    public static Task<PasskeyOptions> Post([CurrentUser] User? user, IPasskeys<User> passkeys) => passkeys.GetRequestOptionsAsync(user);
}
