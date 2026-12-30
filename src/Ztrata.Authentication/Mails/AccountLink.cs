namespace Ztrata.Authentication;

/// <summary>A link to email to a user. Anyone who has it can use it, so don't log it.</summary>
/// <param name="Email">The address to send it to. If the user is changing their email, this is the new one.</param>
/// <param name="Url">The whole address of the page, with the token.</param>
/// <param name="LastsFor">How long the link works.</param>
public sealed record AccountLink(string Email, string Url, TimeSpan LastsFor)
{
    /// <summary>How long the link works in words, such as <c>1 hour</c>.</summary>
    internal string Duration
    {
        get
        {
            var minutes = Math.Max(1, (long)LastsFor.TotalMinutes);
            var (count, unit) = minutes switch
            {
                _ when minutes % (24 * 60) == 0 => (minutes / (24 * 60), "day"),
                _ when minutes % 60 == 0 => (minutes / 60, "hour"),
                _ => (minutes, "minute"),
            };
            return FormattableString.Invariant($"{count} {unit}{(count == 1 ? "" : "s")}");
        }
    }
}
