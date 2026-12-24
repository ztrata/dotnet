using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds jobs, which are types that implement <c>IShouldQueue</c>.</summary>
internal static class QueuePipeline
{
    private const string HandlerName = "HandleAsync";

    public static IncrementalValueProvider<ImmutableArray<JobResult>> Create(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidate(node),
                static (match, token) => Inspect((TypeDeclarationSyntax)match.Node, match.SemanticModel, token))
            .Where(static result => result is not null)
            .Select(static (result, _) => result!)
            .Collect();

    private static bool IsCandidate(SyntaxNode node) =>
        node is TypeDeclarationSyntax { BaseList: not null } and not InterfaceDeclarationSyntax;

    private static JobResult? Inspect(TypeDeclarationSyntax syntax, SemanticModel model, CancellationToken token)
    {
        // An abstract class can't be dispatched, but the jobs that derive from it can.
        if (model.GetDeclaredSymbol(syntax, token) is not { IsAbstract: false } type
            || !type.AllInterfaces.Any(static contract => contract.ToDisplayString() == "Ztrata.Queues.IShouldQueue"))
        {
            return null;
        }

        // Several parts of a partial type can match, so only the first one counts.
        var first = type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(token)).First(IsCandidate);
        if (first != syntax)
        {
            return null;
        }

        var location = syntax.Identifier.GetLocation();
        if (GetProblem(type, model.Compilation) is { } problem)
        {
            return Reject(DiagnosticModel.Create(Diagnostics.JobCannotBeQueued, location, type.Name, problem));
        }

        var handlers = FindHandlers(type);
        if (GetHandlerProblem(handlers, model.Compilation) is { } handlerProblem)
        {
            return Reject(DiagnosticModel.Create(Diagnostics.InvalidJobHandler, location, type.Name, handlerProblem));
        }

        var parameters = handlers[0].Parameters;
        var diagnostics = parameters
            .Select(parameter => GetParameterProblem(parameter) is { } parameterProblem
                ? DiagnosticModel.Create(
                    Diagnostics.JobParameterCannotBeResolved,
                    parameter.Locations.FirstOrDefault(static candidate => candidate.IsInSource) ?? location,
                    parameter.Name,
                    parameterProblem)
                : null)
            .OfType<DiagnosticModel>()
            .ToArray();

        return diagnostics.Length > 0
            ? Reject(diagnostics)
            : new(new(type.ToFullName(), new([.. parameters.Select(ToArgument)])), default);
    }

    private static JobResult Reject(params DiagnosticModel[] diagnostics) => new(null, new(diagnostics));

    private static string? GetProblem(INamedTypeSymbol type, Compilation compilation)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsGenericType)
            {
                return "it is generic, which is not supported yet";
            }
        }

        if (type.IsRefLikeType)
        {
            return "it is a ref struct";
        }

        return type.IsUsable(compilation) ? null : "it is not accessible to generated code; make it internal or public";
    }

    /// <summary>Looks in the type first, then in its base classes.</summary>
    private static IMethodSymbol[] FindHandlers(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            var found = current.GetMembers(HandlerName).OfType<IMethodSymbol>().ToArray();
            if (found.Length > 0)
            {
                return found;
            }
        }

        return [];
    }

    private static string? GetHandlerProblem(IMethodSymbol[] handlers, Compilation compilation)
    {
        if (handlers.Length != 1)
        {
            return handlers.Length == 0 ? "it has no HandleAsync method" : "it has more than one HandleAsync method";
        }

        return handlers[0] switch
        {
            { IsStatic: true } => "its HandleAsync method is static",
            { IsGenericMethod: true } => "its HandleAsync method is generic",
            var handler when !compilation.IsSymbolAccessibleWithin(handler, compilation.Assembly) =>
                "its HandleAsync method is not accessible to generated code; make it internal or public",
            var handler when !handler.ReturnType.IsTask() => "its HandleAsync method does not return a Task or ValueTask",
            _ => null,
        };
    }

    private static string? GetParameterProblem(IParameterSymbol parameter)
    {
        if (parameter.RefKind != RefKind.None)
        {
            return "it is passed by reference";
        }

        if (IsCancellationToken(parameter.Type))
        {
            return null;
        }

        if (!parameter.Type.IsReferenceType || parameter.Type.SpecialType == SpecialType.System_String)
        {
            return "it is not a service; store data the job needs in a property of the job";
        }

        return parameter.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name == "FromKeyedServicesAttribute")
            ? "[FromKeyedServices] is not supported yet"
            : null;
    }

    private static string ToArgument(IParameterSymbol parameter)
    {
        if (IsCancellationToken(parameter.Type))
        {
            return "cancellationToken";
        }

        var method = parameter.IsOptional() ? "GetService" : "GetRequiredService";
        return $"services.{method}<{parameter.Type.ToFullName()}>()";
    }

    private static bool IsCancellationToken(ITypeSymbol type) => type.ToDisplayString() == "System.Threading.CancellationToken";
}
