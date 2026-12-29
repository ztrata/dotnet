using System.Buffers;
using MimeKit;

namespace Ztrata.Mail;

/// <summary>An email address, and the name to show with it.</summary>
public sealed class MailAddress
{
    // These have a meaning in lists of addresses, so one address could otherwise turn into several.
    private static readonly SearchValues<char> Separators = SearchValues.Create("<>(),;");

    /// <param name="email">The address alone, such as <c>ada@example.com</c>.</param>
    /// <param name="name">The name to show with it, if any.</param>
    public MailAddress(string email, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(email);
        if (email.AsSpan().ContainsAny(Separators)
            || email.Any(static c => char.IsControl(c) || char.IsWhiteSpace(c))
            || !MailboxAddress.TryParse(email, out var parsed)
            || string.IsNullOrEmpty(parsed.Domain))
        {
            // Leaves out the address, as exceptions are often logged.
            throw new ArgumentException("This is not a valid email address. Use only the address, such as ada@example.com.", nameof(email));
        }

        Email = email;
        Name = string.IsNullOrWhiteSpace(name) ? null : HeaderText.Clean(name);
    }

    public string Email { get; }

    public string? Name { get; }
}
