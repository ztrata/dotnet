using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds seeders, which are types that implement <c>IDatabaseSeeder</c> from <c>Ztrata.Data.Seeding</c>.</summary>
internal static class SeederPipeline
{
    private const string Namespace = "Ztrata.Data.Seeding";
    private const string SeedName = "SeedAsync";

    public static IncrementalValueProvider<ImmutableArray<SeederResult>> Create(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => QueuePipeline.IsCandidate(node),
                static (match, token) => Inspect((TypeDeclarationSyntax)match.Node, match.SemanticModel, token))
            .Where(static result => result is not null)
            .Select(static (result, _) => result!)
            .Collect();

    private static SeederResult? Inspect(TypeDeclarationSyntax syntax, SemanticModel model, CancellationToken token)
    {
        if (QueuePipeline.FindType(syntax, $"{Namespace}.IDatabaseSeeder", model, token) is not { } type)
        {
            return null;
        }

        var location = syntax.Identifier.GetLocation();
        if (QueuePipeline.GetProblem(type, model.Compilation) is { } problem)
        {
            return Reject(DiagnosticModel.Create(Diagnostics.SeederCannotBeRun, location, type.Name, problem));
        }

        var seed = QueuePipeline.FindMethod(type, SeedName, model.Compilation, out var methodProblem);
        if (seed is null || methodProblem is not null)
        {
            return Reject(DiagnosticModel.Create(
                Diagnostics.InvalidSeederMethod, location, type.Name, methodProblem ?? $"it has no {SeedName} method"));
        }

        var diagnostics = seed.Parameters
            .Select(parameter => QueuePipeline.GetParameterProblem(parameter, "it is not a service") is { } parameterProblem
                ? DiagnosticModel.Create(
                    Diagnostics.SeederParameterCannotBeResolved,
                    parameter.Locations.FirstOrDefault(static candidate => candidate.IsInSource) ?? location,
                    parameter.Name,
                    parameterProblem)
                : null)
            .OfType<DiagnosticModel>()
            .ToArray();

        return diagnostics.Length > 0
            ? Reject(diagnostics)
            : new(new(type.ToFullName(), QueuePipeline.ToArguments(seed), GetOrder(type)), default);
    }

    private static int GetOrder(INamedTypeSymbol type) => type.GetAttributes()
        .Where(static attribute => attribute.AttributeClass?.ToDisplayString() == $"{Namespace}.SeedOrderAttribute")
        .SelectMany(static attribute => attribute.ConstructorArguments)
        .Select(static argument => argument.Value)
        .OfType<int>()
        .FirstOrDefault();

    private static SeederResult Reject(params DiagnosticModel[] diagnostics) => new(null, new(diagnostics));
}
