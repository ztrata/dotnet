using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Pipelines;

internal static class SymbolExtensions
{
    /// <summary>Leaves out type arguments and nullable annotations.</summary>
    public static readonly SymbolDisplayFormat MetadataFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    public static string ToFullName(this ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>Whether the type is a <c>Task</c> or <c>ValueTask</c>, with or without a result.</summary>
    public static bool IsTask(this ITypeSymbol type) =>
        type.ToDisplayString(MetadataFormat) is "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask";

    /// <summary>
    /// Whether the parameter has a default value or accepts null.
    /// Reference types in code without nullable annotations count as optional, as they do in ASP.NET Core.
    /// </summary>
    public static bool IsOptional(this IParameterSymbol parameter) =>
        parameter.HasExplicitDefaultValue
        || parameter.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        || (parameter.Type.IsReferenceType && parameter.Type.NullableAnnotation != NullableAnnotation.NotAnnotated);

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

    /// <summary>Whether generated code can create the attribute.</summary>
    public static bool IsUsable(this AttributeData attribute, Compilation compilation) =>
        attribute.AttributeClass!.IsUsable(compilation)
        && attribute.AttributeConstructor is { } constructor
        && compilation.IsSymbolAccessibleWithin(constructor, compilation.Assembly);

    /// <summary>Writes a C# expression that creates the attribute.</summary>
    public static string ToExpression(this AttributeData attribute)
    {
        var arguments = string.Join(", ", attribute.ConstructorArguments.Select(static argument => argument.ToExpression()));
        var properties = string.Join(", ", attribute.NamedArguments.Select(static argument => $"{argument.Key} = {argument.Value.ToExpression()}"));
        return $"new {attribute.AttributeClass!.ToFullName()}({arguments}){(properties.Length == 0 ? "" : $" {{ {properties} }}")}";
    }

    /// <summary>Writes an attribute argument as a C# expression.</summary>
    public static string ToExpression(this TypedConstant constant) => constant switch
    {
        { IsNull: true } => $"default({constant.Type!.ToFullName()})",
        { Kind: TypedConstantKind.Array } =>
            $"new {constant.Type!.ToFullName()} {{ {string.Join(", ", constant.Values.Select(static value => value.ToExpression()))} }}",
        { Kind: TypedConstantKind.Type } => $"typeof({((ITypeSymbol)constant.Value!).ToFullName()})",
        _ => constant.Type!.ToExpression(constant.Value),
    };
}
