using Microsoft.AspNetCore.Http;

namespace Ztrata.Authentication;

/// <summary>Settings for signing users in. The rules for passwords and locked accounts are in Identity's own <c>IdentityOptions</c>.</summary>
public sealed class AuthOptions
{
    /// <summary>The page that users are sent to if they need to sign in. The page they came from is in its <c>ReturnUrl</c> query parameter.</summary>
    public PathString LoginPath { get; set; } = "/login";

    /// <summary>How long users who want to be remembered stay signed in after their last visit.</summary>
    public TimeSpan RememberFor { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// How often a minute someone can try to sign in from one IP address, and to one account from any address. Each server counts
    /// on its own.
    /// </summary>
    public int AttemptsPerMinute { get; set; } = 20;
}
