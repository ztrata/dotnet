using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds jobs, which are types that implement <c>IShouldQueue</c>.</summary>
internal static class QueuePipeline
{
    private const string HandleName = "HandleAsync";
    private const string FailedName = "FailedAsync";

    public static IncrementalValueProvider<ImmutableArray<JobResult>> Create(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidate(node),
                static (match, token) => Inspect((TypeDeclarationSyntax)match.Node, match.SemanticModel, token))
            .Where(static result => result is not null)
            .Select(static (result, _) => result!)
            .Collect();

    internal static bool IsCandidate(SyntaxNode node) =>
        node is TypeDeclarationSyntax { BaseList: not null } and not InterfaceDeclarationSyntax;

    private static JobResult? Inspect(TypeDeclarationSyntax syntax, SemanticModel model, CancellationToken token)
    {
        if (FindType(syntax, "Ztrata.Queues.IShouldQueue", model, token) is not { } type)
        {
            return null;
        }

        var location = syntax.Identifier.GetLocation();
        if (GetProblem(type, model.Compilation) is { } problem)
        {
            return Reject(DiagnosticModel.Create(Diagnostics.JobCannotBeQueued, location, type.Name, problem));
        }

        var handle = FindMethod(type, HandleName, model.Compilation, out var methodProblem);
        if (handle is null && methodProblem is null)
        {
            methodProblem = "it has no HandleAsync method";
        }

        IMethodSymbol? failed = null;
        if (methodProblem is null)
        {
            failed = FindMethod(type, FailedName, model.Compilation, out methodProblem);
        }

        if (methodProblem is not null)
        {
            return Reject(DiagnosticModel.Create(Diagnostics.InvalidJobMethod, location, type.Name, methodProblem));
        }

        var diagnostics = handle!.Parameters
            .Concat(failed is null ? [] : failed.Parameters)
            .Select(parameter => GetParameterProblem(parameter, "it is not a service; store data the job needs in a property of the job") is { } parameterProblem
                ? DiagnosticModel.Create(
                    Diagnostics.JobParameterCannotBeResolved,
                    parameter.Locations.FirstOrDefault(static candidate => candidate.IsInSource) ?? location,
                    parameter.Name,
                    parameterProblem)
                : null)
            .OfType<DiagnosticModel>()
            .ToList();

        var (retry, attribute) = FindRetry(type);
        if (retry is not null && GetRetryProblem(retry) is { } retryProblem)
        {
            var retryLocation = attribute!.ApplicationSyntaxReference?.GetSyntax(token).GetLocation() ?? location;
            diagnostics.Add(DiagnosticModel.Create(Diagnostics.InvalidRetry, retryLocation, type.Name, retryProblem));
        }

        return diagnostics.Count > 0
            ? Reject([.. diagnostics])
            : new(new(type.ToFullName(), ToArguments(handle), retry, failed is null ? null : ToArguments(failed)), default);
    }

    /// <summary>The declared type, if it implements the interface and this is the first declaration of it that can match.</summary>
    internal static INamedTypeSymbol? FindType(
        TypeDeclarationSyntax syntax, string contract, SemanticModel model, CancellationToken token)
    {
        // An abstract class can't be used by itself, but the types that derive from it can.
        if (model.GetDeclaredSymbol(syntax, token) is not { IsAbstract: false } type
            || !type.AllInterfaces.Any(candidate => candidate.ToDisplayString() == contract))
        {
            return null;
        }

        // Several parts of a partial type can match, so only the first one counts.
        var first = type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(token)).First(IsCandidate);
        return first == syntax ? type : null;
    }

    /// <summary>Looks in the type first, then in its base classes.</summary>
    private static (RetryModel? Retry, AttributeData? Attribute) FindRetry(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                // The values are missing if the attribute itself doesn't compile.
                if (attribute.AttributeClass?.ToDisplayString() == "Ztrata.Queues.RetryAttribute"
                    && attribute.ConstructorArguments.Select(static argument => argument.Value).OfType<int>().ToArray() is { Length: 2 } values)
                {
                    return (new(values[0], values[1]), attribute);
                }
            }
        }

        return default;
    }

    private static string? GetRetryProblem(RetryModel retry) => retry switch
    {
        { Times: < 1 } => "it must retry at least once",
        { Delay: < 0 or > 86400 } => "its delay must be between 0 and 86400 seconds (one day)",
        _ => null,
    };

    private static JobResult Reject(params DiagnosticModel[] diagnostics) => new(null, new(diagnostics));

    internal static string? GetProblem(INamedTypeSymbol type, Compilation compilation)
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

    /// <summary>Looks in the type first, then in its base classes. Finding no method is not reported as a problem.</summary>
    internal static IMethodSymbol? FindMethod(INamedTypeSymbol type, string name, Compilation compilation, out string? problem)
    {
        problem = null;
        for (var current = type; current is not null; current = current.BaseType)
        {
            var found = current.GetMembers(name).OfType<IMethodSymbol>().ToArray();
            if (found.Length > 0)
            {
                problem = found.Length > 1 ? $"it has more than one {name} method" : GetMethodProblem(found[0], compilation);
                return found[0];
            }
        }

        return null;
    }

    private static string? GetMethodProblem(IMethodSymbol method, Compilation compilation) => method switch
    {
        { IsStatic: true } => $"its {method.Name} method is static",
        { IsGenericMethod: true } => $"its {method.Name} method is generic",
        _ when !compilation.IsSymbolAccessibleWithin(method, compilation.Assembly) =>
            $"its {method.Name} method is not accessible to generated code; make it internal or public",
        _ when !method.ReturnType.IsTask() => $"its {method.Name} method does not return a Task or ValueTask",
        _ => null,
    };

    /// <param name="valueProblem">What to say about a parameter that holds data rather than a service.</param>
    internal static string? GetParameterProblem(IParameterSymbol parameter, string valueProblem)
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
            return valueProblem;
        }

        if (IsExceptionType(parameter.Type))
        {
            return parameter.ContainingSymbol.Name != FailedName ? "exceptions are only passed to FailedAsync"
                : IsException(parameter.Type) ? null
                : "it can be any exception; use Exception as its type";
        }

        return parameter.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name == "FromKeyedServicesAttribute")
            ? "[FromKeyedServices] is not supported yet"
            : null;
    }

    internal static EquatableArray<string> ToArguments(IMethodSymbol method) => new([.. method.Parameters.Select(ToArgument)]);

    private static string ToArgument(IParameterSymbol parameter)
    {
        if (IsCancellationToken(parameter.Type))
        {
            return "cancellationToken";
        }

        if (IsException(parameter.Type))
        {
            return "exception";
        }

        var method = parameter.IsOptional() ? "GetService" : "GetRequiredService";
        return $"services.{method}<{parameter.Type.ToFullName()}>()";
    }

    private static bool IsCancellationToken(ITypeSymbol type) => type.ToDisplayString() == "System.Threading.CancellationToken";

    private static bool IsException(ITypeSymbol type) => type.ToDisplayString(SymbolExtensions.MetadataFormat) == "System.Exception";

    /// <summary>Whether the type is <c>Exception</c> or derives from it.</summary>
    private static bool IsExceptionType(ITypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (IsException(current))
            {
                return true;
            }
        }

        return false;
    }
}
