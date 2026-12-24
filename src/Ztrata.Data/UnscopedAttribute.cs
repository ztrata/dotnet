namespace Ztrata.Data;

/// <summary>
/// Loads a model in a route by its key alone, without checking that it belongs to the model before it in the path.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class UnscopedAttribute : Attribute;
