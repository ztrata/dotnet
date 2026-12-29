using System.ComponentModel;
using System.Text.Json;

namespace Ztrata.Authentication;

/// <summary>Writes the key of a user as text, for the cookie, and reads it again.</summary>
internal static class UserKey<TKey>
    where TKey : notnull
{
    private static readonly TypeConverter Converter = TypeDescriptor.GetConverter(typeof(TKey));

    // Types without a converter, such as a record around a Guid, are written as JSON.
    private static readonly bool HasConverter = Converter.CanConvertFrom(typeof(string)) && Converter.CanConvertTo(typeof(string));

    public static string Write(TKey key) => HasConverter ? Converter.ConvertToInvariantString(key)! : JsonSerializer.Serialize(key);

    /// <summary>Returns false if the text isn't a key, such as when a cookie is from before the type of the key was changed.</summary>
    public static bool TryRead(string text, out TKey? key)
    {
        try
        {
            key = HasConverter ? (TKey?)Converter.ConvertFromInvariantString(text) : JsonSerializer.Deserialize<TKey>(text);
            return key is not null;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or JsonException or NotSupportedException or OverflowException)
        {
            key = default;
            return false;
        }
    }
}
