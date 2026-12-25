namespace Ztrata.Data;

/// <summary>
/// Put this on a property that holds the key of another model, to relate the two without a navigation property.
/// The relationship is optional if the property can be null.
/// </summary>
/// <typeparam name="TModel">The model that the key is for.</typeparam>
[AttributeUsage(AttributeTargets.Property)]
public sealed class BelongsToAttribute<TModel> : Attribute, IBelongsTo
    where TModel : Model
{
    Type IBelongsTo.Model => typeof(TModel);
}

/// <summary>Reads a <see cref="BelongsToAttribute{TModel}"/> without knowing its type.</summary>
internal interface IBelongsTo
{
    Type Model { get; }
}
