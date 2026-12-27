using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Ztrata.Queues;

/// <summary>
/// Makes sure that a job is the same after it is written as JSON and read back.
/// Errors only name properties and types, because a job's data may be private.
/// </summary>
internal static class JobDataCheck
{
    /// <exception cref="JsonException">The copy has another value, or a value of another type.</exception>
    public static void ThrowIfChanged(object original, string data, Type type, JsonSerializerOptions options)
    {
        var copy = JsonSerializer.Deserialize(data, type, options);
        CompareValues(data, JsonSerializer.Serialize(copy, type, options));

        // JSON looks the same for values of different types, such as a string and the JsonElement that replaces it in an object property.
        CompareTypes(original, copy, type, path: "", options);
    }

    private static void CompareValues(string before, string after)
    {
        using var original = JsonDocument.Parse(before);
        using var copy = JsonDocument.Parse(after);
        if (JsonElement.DeepEquals(original.RootElement, copy.RootElement))
        {
            return;
        }

        var name = original.RootElement.ValueKind == JsonValueKind.Object && copy.RootElement.ValueKind == JsonValueKind.Object
            ? original.RootElement.EnumerateObject()
                .Where(property => !copy.RootElement.TryGetProperty(property.Name, out var value) || !JsonElement.DeepEquals(property.Value, value))
                .Select(static property => $"'{property.Name}'")
                .FirstOrDefault()
            : null;
        throw new JsonException(
            $"{name ?? "A value"} is different after it is read back. Set it in the constructor or with a public setter, or leave it out with [JsonIgnore].");
    }

    /// <param name="declared">The type that JSON is written and read as, which can be a base of the actual one.</param>
    private static void CompareTypes(object? original, object? copy, Type declared, string path, JsonSerializerOptions options)
    {
        // The values have been compared by now, so both are null or neither is.
        if (original is null || copy is null)
        {
            return;
        }

        var info = options.GetTypeInfo(declared);
        if ((declared == typeof(object) || info.Kind == JsonTypeInfoKind.Object) && original.GetType() != copy.GetType())
        {
            throw new JsonException(
                $"'{path}' holds a '{original.GetType()}', but would be read back as a '{copy.GetType()}'. Declare it as the type it holds, or use a converter that keeps the type.");
        }

        switch (info.Kind)
        {
            case JsonTypeInfoKind.Object:
                foreach (var property in options.GetTypeInfo(original.GetType()).Properties)
                {
                    // A converter decides for itself what to read, but an object property has to end up with the same type.
                    if (property.Get is { } get && (property.CustomConverter is null || property.PropertyType == typeof(object)))
                    {
                        var name = path.Length == 0 ? property.Name : $"{path}.{property.Name}";
                        CompareTypes(get(original), get(copy), property.PropertyType, name, options);
                    }
                }

                break;

            // The collection itself may be of another type, such as a list for an array in an IReadOnlyList property.
            case JsonTypeInfoKind.Enumerable when NeedsCheck(info.ElementType, options):
                foreach (var (first, second) in ((IEnumerable)original).Cast<object?>().Zip(((IEnumerable)copy).Cast<object?>()))
                {
                    CompareTypes(first, second, info.ElementType!, $"{path}[]", options);
                }

                break;

            case JsonTypeInfoKind.Dictionary when NeedsCheck(info.ElementType, options):
                // Not every dictionary keeps its order.
                var copies = GetEntries(copy).ToDictionary(static entry => entry.Key, static entry => entry.Value);
                foreach (var (key, value) in GetEntries(original))
                {
                    if (!copies.TryGetValue(key, out var other))
                    {
                        throw new JsonException($"A key in '{path}' is different after it is read back.");
                    }

                    CompareTypes(value, other, info.ElementType!, $"{path}[]", options);
                }

                break;
        }
    }

    /// <summary>Whether values of a type can be read back as another one, or contain others that can.</summary>
    private static bool NeedsCheck(Type? type, JsonSerializerOptions options) =>
        type is not null && (type == typeof(object) || options.GetTypeInfo(type).Kind != JsonTypeInfoKind.None);

    private static IEnumerable<(object Key, object? Value)> GetEntries(object dictionary)
    {
        foreach (var entry in (IEnumerable)dictionary)
        {
            // Generic dictionaries have a KeyValuePair for each entry, and others a DictionaryEntry.
            var type = entry.GetType();
            yield return (type.GetProperty("Key")!.GetValue(entry)!, type.GetProperty("Value")!.GetValue(entry));
        }
    }
}
