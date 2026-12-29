namespace Ztrata.Mail;

internal static class HeaderText
{
    /// <summary>
    /// Replaces line breaks and other control characters with spaces. Names and subjects often hold what a user typed,
    /// and a line break could otherwise add headers to the email, such as more recipients.
    /// </summary>
    public static string Clean(string text) =>
        string.Create(text.Length, text, static (span, text) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = char.IsControl(text[i]) || text[i] is '\u2028' or '\u2029' ? ' ' : text[i];
            }
        }).Trim();
}
