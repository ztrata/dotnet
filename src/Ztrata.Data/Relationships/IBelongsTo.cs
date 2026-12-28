namespace Ztrata.Data;

/// <summary>Reads a <see cref="BelongsToAttribute{TModel}"/> without knowing its type.</summary>
internal interface IBelongsTo
{
    Type Model { get; }
}
