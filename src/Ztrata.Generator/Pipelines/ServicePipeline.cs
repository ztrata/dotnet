using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds classes marked with a lifetime attribute.</summary>
internal static class ServicePipeline
{
    private const string AttributeNamespace = "Ztrata.DependencyInjection";

    private static readonly string[] Lifetimes = ["Singleton", "Scoped", "Transient"];

    public static IncrementalValueProvider<ImmutableArray<ServiceResult>> Create(IncrementalGeneratorInitializationContext context) =>
        Find(context, "Singleton")
            .Combine(Find(context, "Scoped"))
            .Combine(Find(context, "Transient"))
            .Select(static (found, _) => found.Left.Left.AddRange(found.Left.Right).AddRange(found.Right));

    private static IncrementalValueProvider<ImmutableArray<ServiceResult>> Find(
        IncrementalGeneratorInitializationContext context,
        string lifetime) =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName(
                $"{AttributeNamespace}.{lifetime}Attribute",
                static (node, _) => node is TypeDeclarationSyntax,
                (match, _) => Inspect(match, lifetime))
            .Where(static result => result is not null)
            .Select(static (result, _) => result!)
            .Collect();

    private static ServiceResult? Inspect(GeneratorAttributeSyntaxContext match, string lifetime)
    {
        var type = (INamedTypeSymbol)match.TargetSymbol;
        var location = ((TypeDeclarationSyntax)match.TargetNode).Identifier.GetLocation();

        var lifetimes = type.GetAttributes().Select(GetLifetime).Where(static found => found is not null).ToArray();
        if (lifetimes.Length > 1)
        {
            // Every lifetime attribute matches this class, so only the first one reports the problem.
            return lifetimes[0] == lifetime
                ? new(null, DiagnosticModel.Create(Diagnostics.MultipleLifetimes, location, type.Name))
                : null;
        }

        var compilation = match.SemanticModel.Compilation;
        if (GetProblem(type, compilation) is { } problem)
        {
            return new(null, DiagnosticModel.Create(Diagnostics.ServiceCannotBeRegistered, location, type.Name, problem));
        }

        var contracts = type.AllInterfaces.Where(candidate => !candidate.IsSystemType() && candidate.IsUsable(compilation));
        var baseTypeArgument = match.Attributes[0].NamedArguments.FirstOrDefault(static argument => argument.Key == "BaseType").Value;
        if (baseTypeArgument.Value is { } baseType)
        {
            if (baseType is not INamedTypeSymbol contract || !IsBaseType(type, contract) || !contract.IsUsable(compilation))
            {
                return new(null, DiagnosticModel.Create(Diagnostics.InvalidServiceBaseType, location, type.Name));
            }

            contracts = contracts.Append(contract);
        }

        var names = contracts
            .Select(static candidate => candidate.ToFullName())
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        return new(new(lifetime, type.ToFullName(), new(names)), null);
    }

    private static bool IsBaseType(INamedTypeSymbol type, INamedTypeSymbol contract)
    {
        for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(parent, contract))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the class is registered by <c>AddZtrata()</c>.</summary>
    public static bool IsService(ITypeSymbol type) => type.GetAttributes().Any(static attribute => GetLifetime(attribute) is not null);

    private static string? GetLifetime(AttributeData attribute) =>
        attribute.AttributeClass is { } type && type.ContainingNamespace.ToDisplayString() == AttributeNamespace
            ? Lifetimes.FirstOrDefault(lifetime => type.Name == lifetime + "Attribute")
            : null;

    /// <summary>Why generated code can't register the class, to go after "it is".</summary>
    public static string? GetProblem(INamedTypeSymbol type, Compilation compilation) => type switch
    {
        { IsStatic: true } => "static",
        { IsAbstract: true } => "abstract",
        { IsGenericType: true } => "generic, which is not supported yet",
        _ when !type.IsUsable(compilation) => "not accessible to generated code; make it internal or public",
        _ => null,
    };
}
