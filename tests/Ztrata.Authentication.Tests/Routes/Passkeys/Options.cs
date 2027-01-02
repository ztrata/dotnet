namespace Ztrata.Authentication.Tests.Routes.Passkeys;

public static class Options
{
    public static Task<PasskeyOptions> Post([CurrentUser] User user, IPasskeys<User> passkeys) => passkeys.GetCreationOptionsAsync(user);
}
