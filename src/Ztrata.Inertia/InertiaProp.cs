using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ztrata.Inertia;

/// <summary>A prop with its own rules for when it is sent. Create one with the methods on <see cref="Inertia"/>.</summary>
[JsonConverter(typeof(InertiaPropConverter))]
public abstract class InertiaProp
{
    private protected InertiaProp(PropKind kind, string? group)
    {
        Kind = kind;
        Group = group;
    }

    internal PropKind Kind { get; }

    internal string? Group { get; }

    internal abstract Type ValueType { get; }

    internal abstract Task<object?> GetValueAsync();
}

internal sealed class InertiaProp<T>(PropKind kind, Func<Task<T>> get, string? group = null) : InertiaProp(kind, group)
{
    internal override Type ValueType => typeof(T);

    internal override async Task<object?> GetValueAsync() => await get();
}

internal enum PropKind
{
    Optional,
    Deferred,
    Always,
}

/// <summary>Props are resolved before anything is written, so one that gets here is in a place where it can't work.</summary>
internal sealed class InertiaPropConverter : JsonConverter<InertiaProp>
{
    public override InertiaProp Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException();

    public override void Write(Utf8JsonWriter writer, InertiaProp value, JsonSerializerOptions options) =>
        throw new NotSupportedException("Optional, Defer and Always only work on a page's own props, not inside another object.");
}
