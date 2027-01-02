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

    /// <summary>The page to choose a new password on. Links in emails go there, with a <c>token</c> query parameter.</summary>
    public PathString ResetPasswordPath { get; set; } = "/reset-password";

    /// <summary>
    /// The page to confirm an email on. Links in emails go there, with a <c>token</c> query parameter. Users who open a page with
    /// <c>[RequireConfirmedEmail]</c> before they have confirmed theirs are sent there without one.
    /// </summary>
    public PathString ConfirmEmailPath { get; set; } = "/confirm-email";

    /// <summary>
    /// The page to enter the password again on. Users who open a page with <c>[RequireRecentLogin]</c> too long after they signed in
    /// are sent there. The page they came from is in its <c>ReturnUrl</c> query parameter.
    /// </summary>
    public PathString ConfirmLoginPath { get; set; } = "/confirm-password";

    /// <summary>How long after signing in users can open routes with <c>[RequireRecentLogin]</c>.</summary>
    public TimeSpan RecentLoginsLastFor { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How long a link to reset a password works, unless it is used before that.</summary>
    public TimeSpan ResetLinksLastFor { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How long a link to confirm an email works.</summary>
    public TimeSpan ConfirmationLinksLastFor { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    /// How often an hour links can be asked for with one email. Asking also counts towards <see cref="AttemptsPerMinute"/> for the
    /// IP address. Each server counts on its own.
    /// </summary>
    public int EmailsPerHour { get; set; } = 5;
}
