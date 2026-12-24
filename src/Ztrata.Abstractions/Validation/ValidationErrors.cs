namespace Ztrata.Validation;

/// <summary>Collects what is wrong with a request body.</summary>
public sealed class ValidationErrors
{
    private readonly List<KeyValuePair<string, string>> _items = [];

    /// <summary>Each error, with the name of its property first. The name is empty if the error is about the whole object.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Items => _items;

    /// <summary>Adds an error about one property.</summary>
    /// <param name="property">The property's name in code, as in <c>nameof(Email)</c>.</param>
    public void Add(string property, string message) => _items.Add(new(property, message));

    /// <summary>Adds an error about the object as a whole.</summary>
    public void Add(string message) => Add("", message);
}
