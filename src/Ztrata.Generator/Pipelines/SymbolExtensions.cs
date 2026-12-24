using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Pipelines;

internal static class SymbolExtensions
{
    public static string ToFullName(this ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>Whether generated code in the same project can refer to the type.</summary>
    public static bool IsUsable(this INamedTypeSymbol type, Compilation compilation)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal)
            {
                return false;
            }
        }

        return compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);
    }

    /// <summary>Whether the type is in the <c>System</c> namespace or one below it.</summary>
    public static bool IsSystemType(this ITypeSymbol type)
    {
        var root = type.ContainingNamespace;
        while (root?.ContainingNamespace is { IsGlobalNamespace: false } parent)
        {
            root = parent;
        }

        return root?.Name == "System";
    }

    /// <summary>Writes a compile-time constant as a C# expression.</summary>
    public static string ToExpression(this ITypeSymbol type, object? value)
    {
        var name = type.ToFullName();
        return value switch
        {
            null => $"default({name})",
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            bool flag => flag ? "true" : "false",
            decimal number => $"({name})({number.ToString(CultureInfo.InvariantCulture)}m)",
            float.NaN or double.NaN => $"({name})double.NaN",
            float.PositiveInfinity or double.PositiveInfinity => $"({name})double.PositiveInfinity",
            float.NegativeInfinity or double.NegativeInfinity => $"({name})double.NegativeInfinity",
            _ => $"({name})({SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false)})",
        };
    }

    /// <summary>Writes an attribute argument as a C# expression.</summary>
    public static string ToExpression(this TypedConstant constant) => constant switch
    {
        { IsNull: true } => $"default({constant.Type!.ToFullName()})",
        { Kind: TypedConstantKind.Array } =>
            $"new {constant.Type!.ToFullName()} {{ {string.Join(", ", constant.Values.Select(ToExpression))} }}",
        { Kind: TypedConstantKind.Type } => $"typeof({((ITypeSymbol)constant.Value!).ToFullName()})",
        _ => constant.Type!.ToExpression(constant.Value),
    };
}
