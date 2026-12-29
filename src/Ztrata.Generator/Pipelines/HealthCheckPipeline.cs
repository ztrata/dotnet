using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds classes marked with <c>[HealthCheck]</c>, and those that have <c>[HealthChecks]</c> by mistake.</summary>
internal static class HealthCheckPipeline
{
    public static IncrementalValueProvider<ImmutableArray<HealthCheckResult>> Create(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "Ztrata.Health.HealthCheckAttribute",
                static (node, _) => node is TypeDeclarationSyntax,
                static (match, _) => Inspect(match))
            .Collect()
            .Combine(FindMistakes(context))
            .Select(static (results, _) => RejectDuplicates(results.Left).AddRange(results.Right));

    /// <summary>The names are easy to mix up, and outside the Routes folder nothing else would say that the check is never registered.</summary>
    private static IncrementalValueProvider<ImmutableArray<HealthCheckResult>> FindMistakes(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "Ztrata.Health.HealthChecksAttribute",
                static (node, _) => node is TypeDeclarationSyntax,
                static (match, _) =>
                {
                    var type = (INamedTypeSymbol)match.TargetSymbol;
                    var location = LocationModel.From(((TypeDeclarationSyntax)match.TargetNode).Identifier.GetLocation());
                    return IsHealthCheck(type)
                        ? new HealthCheckResult(null, "", location, DiagnosticModel.Create(
                            Diagnostics.InvalidHealthCheck, location, type.Name, "[HealthChecks] is for files in the Routes folder; use [HealthCheck] instead"))
                        : null;
                })
            .Where(static result => result is not null)
            .Select(static (result, _) => result!)
            .Collect();

    private static bool IsHealthCheck(INamedTypeSymbol type) => type.AllInterfaces.Any(static contract =>
        contract.ToDisplayString() == "Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck");

    private static HealthCheckResult Inspect(GeneratorAttributeSyntaxContext match)
    {
        var type = (INamedTypeSymbol)match.TargetSymbol;
        var location = LocationModel.From(((TypeDeclarationSyntax)match.TargetNode).Identifier.GetLocation());
        var attribute = match.Attributes[0];
        var name = attribute.ConstructorArguments.FirstOrDefault().Value as string ?? "";

        var problem = ServicePipeline.GetProblem(type, match.SemanticModel.Compilation) is { } typeProblem ? $"it is {typeProblem}"
            : !IsHealthCheck(type) ? "it does not implement IHealthCheck"
            : string.IsNullOrWhiteSpace(name) ? "its name is empty"
            : null;

        return problem is null
            ? new(new(type.ToFullName(), attribute.ToExpression()), name, location, null)
            : new(null, name, location, DiagnosticModel.Create(Diagnostics.InvalidHealthCheck, location, type.Name, problem));
    }

    private static ImmutableArray<HealthCheckResult> RejectDuplicates(ImmutableArray<HealthCheckResult> results)
    {
        // ASP.NET Core ignores case too, but only finds out when the checks first run.
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return
        [
            .. results.Select(result =>
            {
                if (result.Check is not { } check)
                {
                    return result;
                }

                var type = check.Type.Replace("global::", "");
                if (!seen.TryGetValue(result.Name, out var other))
                {
                    seen.Add(result.Name, type);
                    return result;
                }

                return result with
                {
                    Check = null,
                    Diagnostic = DiagnosticModel.Create(
                        Diagnostics.InvalidHealthCheck, result.Location, type, $"'{other}' is already named '{result.Name}'"),
                };
            }),
        ];
    }
}
