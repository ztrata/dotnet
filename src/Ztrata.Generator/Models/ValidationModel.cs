namespace Ztrata.Generator.Models;

/// <summary>The rules for a handler parameter.</summary>
/// <param name="DisplayName">A C# expression for the name to use in messages.</param>
/// <param name="Rules">C# expressions that create the attributes on the parameter.</param>
/// <param name="Validators">How to check its type, and every type within it. Empty if none of them has rules.</param>
internal sealed record ParameterValidation(string DisplayName, EquatableArray<string> Rules, EquatableArray<ValidatorModel> Validators);

/// <summary>How to check one type.</summary>
/// <param name="ItemType">The type to check each item as, if this is a collection or dictionary.</param>
/// <param name="IsDictionary">Whether the items are the values of a dictionary.</param>
/// <param name="Rules">C# expressions that create the attributes on the type.</param>
/// <param name="DerivedTypes">The types that JSON can create in place of this one.</param>
/// <param name="ValidateArguments">What to pass to its <c>ValidateAsync</c> method, if it has one.</param>
internal sealed record ValidatorModel(
    string Type,
    string? ItemType,
    string? Enumerable,
    bool IsDictionary,
    bool IsImmutableArray,
    EquatableArray<ValidatedProperty> Properties,
    EquatableArray<string> Rules,
    EquatableArray<string> DerivedTypes,
    bool IsValidatableObject,
    EquatableArray<string>? ValidateArguments);

/// <param name="JsonName">The name from <c>[JsonPropertyName]</c>.</param>
/// <param name="ValueType">The type to check the value as, if it has rules of its own.</param>
internal sealed record ValidatedProperty(string Name, string? JsonName, string DisplayName, EquatableArray<string> Rules, string? ValueType);
