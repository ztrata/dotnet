using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Ztrata.Generator.Models;

/// <summary>A source location that can be cached, because it holds no reference to a syntax tree.</summary>
internal sealed record LocationModel(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationModel From(Location location) =>
        new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);
}

/// <summary>A diagnostic that can be cached.</summary>
internal sealed record DiagnosticModel(DiagnosticDescriptor Descriptor, LocationModel Location, EquatableArray<string> Arguments)
{
    public static DiagnosticModel Create(DiagnosticDescriptor descriptor, Location location, params string[] arguments) =>
        Create(descriptor, LocationModel.From(location), arguments);

    public static DiagnosticModel Create(DiagnosticDescriptor descriptor, LocationModel location, params string[] arguments) =>
        new(descriptor, location, new(arguments));

    public Diagnostic ToDiagnostic() => Diagnostic.Create(
        Descriptor,
        Microsoft.CodeAnalysis.Location.Create(Location.FilePath, Location.Span, Location.LineSpan),
        [.. Arguments]);
}
