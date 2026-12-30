using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Ztrata.Authentication;

/// <summary>What a link is for. A token for one can't be used for the other.</summary>
internal enum LinkPurpose
{
    ResetPassword,
    ConfirmEmail,
}

/// <param name="Email">The address that the link was sent to.</param>
/// <param name="Stamp">The user's security stamp, for links that must stop working once it changes.</param>
internal sealed record LinkToken(string UserId, string Email, string? Stamp, DateTimeOffset Expires);

/// <summary>Writes and reads the tokens in links. They are encrypted, so they can't be changed, and don't show whose they are.</summary>
internal sealed class LinkTokens(IDataProtectionProvider protection, TimeProvider clock)
{
    public string Write(LinkPurpose purpose, string userId, string email, string? stamp, TimeSpan lastsFor) =>
        GetProtector(purpose).Protect(JsonSerializer.Serialize(new LinkToken(userId, email, stamp, clock.GetUtcNow() + lastsFor)));

    /// <summary>Returns null if the token has expired, or isn't one of ours.</summary>
    public LinkToken? Read(LinkPurpose purpose, string token)
    {
        try
        {
            var link = JsonSerializer.Deserialize<LinkToken>(GetProtector(purpose).Unprotect(token));
            return link?.Expires > clock.GetUtcNow() ? link : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector GetProtector(LinkPurpose purpose) => protection.CreateProtector("Ztrata.Authentication.Links", purpose.ToString());
}
