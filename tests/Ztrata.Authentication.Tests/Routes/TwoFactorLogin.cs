using Microsoft.AspNetCore.Http;

namespace Ztrata.Authentication.Tests.Routes;

public static class TwoFactorLogin
{
    public static async Task<IResult> Post(Code body, IAuthenticator<User> auth) =>
        await auth.CompleteTwoFactorAsync(body.AuthenticatorCode, body.RecoveryCode) is { } result
            ? result
            : TypedResults.Unauthorized();

    public sealed record Code(string? AuthenticatorCode, string? RecoveryCode);
}
