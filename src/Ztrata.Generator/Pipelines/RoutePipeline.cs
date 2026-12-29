using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds the endpoints in the project's <c>Routes</c> folder.</summary>
internal static class RoutePipeline
{
    public static IncrementalValueProvider<ResolvedRouteFile> Create(IncrementalGeneratorInitializationContext context)
    {
        var projectDirectory = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            options.GlobalOptions.TryGetValue("build_property.ProjectDir", out var directory) ? directory : null);

        return context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is CompilationUnitSyntax && RoutePath.MayBeRoute(node.SyntaxTree.FilePath),
                static (match, token) => Inspect((CompilationUnitSyntax)match.Node, match.SemanticModel, token))
            .Combine(projectDirectory)
            .Select(static (input, _) => input is ({ } file, { Length: > 0 } directory) ? Resolve(file, directory) : null)
            .Where(static file => file is not null)
            .Select(static (file, _) => file!)
            .Collect()
            .Select(static (files, _) => Merge(files));
    }

    /// <summary>Reads the route class in a file. Returns null if the file declares no types.</summary>
    private static RouteFile? Inspect(CompilationUnitSyntax root, SemanticModel model, CancellationToken token)
    {
        var filePath = root.SyntaxTree.FilePath;
        var types = root
            .DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<MemberDeclarationSyntax>()
            .Where(static member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            .ToArray();
        if (types.Length == 0)
        {
            return null;
        }

        var routeClasses = types
            .OfType<ClassDeclarationSyntax>()
            .Where(static type => type.Modifiers.Any(SyntaxKind.StaticKeyword))
            .Select(type =>
            {
                var symbol = model.GetDeclaredSymbol(type, token)!;
                return (
                    Type: type,
                    Symbol: symbol,
                    Methods: type.Members.OfType<MethodDeclarationSyntax>().Where(IsVerb).ToArray(),
                    HealthRoute: HandlerInspector.FindHealthRoute(symbol));
            })
            .Where(static candidate => candidate.Methods.Length > 0 || candidate.HealthRoute is not null)
            .ToArray();

        if (routeClasses.Length != 1)
        {
            var fileName = Path.GetFileName(filePath);
            var diagnostic = routeClasses.Length == 0
                ? DiagnosticModel.Create(Diagnostics.NoRouteClass, types[0].GetLocation(), fileName)
                : DiagnosticModel.Create(
                    Diagnostics.MultipleRouteClasses,
                    routeClasses[1].Type.Identifier.GetLocation(),
                    fileName,
                    routeClasses[1].Type.Identifier.Text);
            return new(filePath, default, diagnostic);
        }

        if (routeClasses[0] is { HealthRoute: { } healthRoute } health)
        {
            var handler = HandlerInspector.InspectHealthRoute(health.Symbol, healthRoute, health.Methods.Length > 0, model.Compilation);
            return new(filePath, new([new(handler, LocationModel.From(health.Type.Identifier.GetLocation()), default)]), null);
        }

        var handlers = routeClasses[0].Methods.Select(syntax =>
        {
            var method = model.GetDeclaredSymbol(syntax, token)!;
            return new LocatedHandler(
                HandlerInspector.Inspect(method, model.Compilation),
                LocationModel.From(syntax.Identifier.GetLocation()),
                new([.. syntax.ParameterList.Parameters.Select(static parameter => LocationModel.From(parameter.GetLocation()))]));
        });
        return new(filePath, new([.. handlers]), null);
    }

    private static bool IsVerb(MethodDeclarationSyntax method) =>
        method.Identifier.Text is "Get" or "Post" or "Put" or "Patch" or "Delete"
        && method.Modifiers.Any(SyntaxKind.PublicKeyword)
        && method.Modifiers.Any(SyntaxKind.StaticKeyword);

    /// <summary>Combines what a file contains with the URL its path stands for.</summary>
    private static ResolvedRouteFile? Resolve(RouteFile file, string projectDirectory)
    {
        if (RoutePath.GetRelative(file.FilePath, projectDirectory) is not { } relativePath)
        {
            return null;
        }

        if (file.Diagnostic is { } diagnostic)
        {
            return new(default, new([diagnostic]));
        }

        var segments = RoutePath.Parse(relativePath, out var problem);
        if (problem is not null)
        {
            return new(default, new([DiagnosticModel.Create(Diagnostics.InvalidRoutePath, file.Handlers.First().Location, relativePath, problem)]));
        }

        var routes = new List<LocatedRoute>();
        var diagnostics = new List<DiagnosticModel>();
        foreach (var located in file.Handlers)
        {
            var errorsBefore = diagnostics.Count;
            var route = ResolveHandler(located, relativePath, segments, diagnostics);
            if (diagnostics.Count == errorsBefore)
            {
                routes.Add(route);
            }
        }

        return new(new([.. routes]), new([.. diagnostics]));
    }

    private static LocatedRoute ResolveHandler(
        LocatedHandler located,
        string relativePath,
        IReadOnlyList<RouteSegment> segments,
        List<DiagnosticModel> diagnostics)
    {
        var handler = located.Handler;
        if (handler.HealthRoute is not null)
        {
            var problem = handler.Problem
                ?? (segments.Any(static segment => segment.IsParameter) ? "its file path has a parameter, which it can't use" : null);
            if (problem is not null)
            {
                diagnostics.Add(DiagnosticModel.Create(Diagnostics.InvalidHealthRoute, located.Location, handler.Method.Split('.', ':').Last(), problem));
            }

            var url = "/" + string.Join("/", segments.Select(static segment => segment.Text));
            return new(new(relativePath, url, handler), $"{handler.Verb} {(segments.Count == 0 ? "" : url)}", located.Location);
        }

        if (handler.Problem is { } handlerProblem)
        {
            diagnostics.Add(DiagnosticModel.Create(Diagnostics.InvalidHandler, located.Location, GetShortName(handler), handlerProblem));
        }

        var parameters = new List<ParameterModel>();
        foreach (var (parameter, location) in handler.Parameters.Zip(located.ParameterLocations, static (parameter, location) => (parameter, location)))
        {
            var isInPath = segments.Any(segment => segment.Matches(parameter.BindingName));
            var resolved = parameter.Source == ParameterSource.RouteOrQuery
                ? parameter with { Source = isInPath ? ParameterSource.Route : ParameterSource.Query }
                : parameter;

            // A name is only missing when an attribute says the model comes from somewhere else.
            if (resolved is { Key: { } key, Source: not (ParameterSource.Query or ParameterSource.Body), BindingName.Length: > 0 })
            {
                if (isInPath)
                {
                    // The path holds the key, and the model is looked up with it.
                    resolved = resolved with
                    {
                        Source = ParameterSource.Route,
                        ParsedType = key.Type,
                        Parser = key.Parser,
                        Constraint = key.Constraint,
                        Problem = resolved.Problem ?? (key.Parser == ParameterParser.None ? "its key cannot be read from a URL" : null)
                            ?? (resolved.Validation?.Rules.Any() == true ? "validation rules cannot be used on a model that is loaded by its key" : null),
                        // Rules on the model are for new data, not for what is already in the database.
                        Validation = null,
                        Key = key with { Position = segments.TakeWhile(segment => !segment.Matches(resolved.BindingName)).Count() },
                    };
                }
                else if (resolved.Source == ParameterSource.Service)
                {
                    resolved = resolved with { Problem = resolved.Problem ?? $"the file path has no [{resolved.BindingName}] to look it up with" };
                }
            }

            // The name says it comes from the path, but its type can't be parsed.
            if (isInPath && resolved.Source is (ParameterSource.Service or ParameterSource.ServiceOrBody))
            {
                resolved = resolved with { Source = ParameterSource.Route, Problem = HandlerInspector.CannotParse };
            }

            var problem = resolved.Problem;
            if (problem is null && resolved.Source == ParameterSource.Route && !isInPath)
            {
                problem = $"the file path has no [{resolved.BindingName}]";
            }
            else if (problem is null && resolved.Source == ParameterSource.Body && parameters.Any(static other => other.Source == ParameterSource.Body))
            {
                problem = "another parameter already reads the request body";
            }

            if (problem is not null)
            {
                diagnostics.Add(DiagnosticModel.Create(Diagnostics.ParameterCannotBeBound, location, parameter.Name, problem));
            }

            parameters.Add(resolved);
        }

        var pattern = new StringBuilder();
        var matchKey = new StringBuilder(handler.Verb).Append(' ');
        foreach (var segment in segments)
        {
            pattern.Append('/');
            matchKey.Append('/');
            if (!segment.IsParameter)
            {
                pattern.Append(segment.Text);
                matchKey.Append(segment.Text);
                continue;
            }

            var parameter = parameters.FirstOrDefault(candidate =>
                candidate.Source == ParameterSource.Route && segment.Matches(candidate.BindingName));
            if (parameter is null)
            {
                diagnostics.Add(DiagnosticModel.Create(
                    Diagnostics.MissingRouteParameter,
                    located.Location,
                    GetShortName(handler),
                    segment.ParameterName,
                    segment.Text));
            }

            var constraint = parameter?.Constraint is { } name ? ":" + name : "";
            pattern.Append('{').Append(segment.ParameterName).Append(constraint).Append('}');
            matchKey.Append('{').Append(constraint).Append('}');
        }

        if (segments.Count == 0)
        {
            pattern.Append('/');
        }

        var route = new RouteModel(relativePath, pattern.ToString(), handler with { Parameters = new([.. parameters]) });
        return new(route, matchKey.ToString(), located.Location);
    }

    /// <summary>Joins all files in a stable order and rejects routes that would clash.</summary>
    private static ResolvedRouteFile Merge(ImmutableArray<ResolvedRouteFile> files)
    {
        var diagnostics = files.SelectMany(static file => file.Diagnostics).ToList();
        var routes = new List<LocatedRoute>();
        var seen = new Dictionary<string, LocatedRoute>(StringComparer.Ordinal);

        foreach (var located in files
            .SelectMany(static file => file.Routes)
            .OrderBy(static located => located.Route.Pattern, StringComparer.Ordinal)
            .ThenBy(static located => located.Route.Handler.Verb, StringComparer.Ordinal)
            .ThenBy(static located => located.Route.File, StringComparer.Ordinal))
        {
            if (seen.TryGetValue(located.MatchKey, out var other))
            {
                diagnostics.Add(DiagnosticModel.Create(
                    Diagnostics.DuplicateRoute,
                    located.Location,
                    located.Route.Handler.Verb,
                    located.Route.Pattern,
                    other.Route.File));
                continue;
            }

            seen.Add(located.MatchKey, located);
            routes.Add(located);
        }

        return new(new([.. routes]), new([.. diagnostics]));
    }

    private static string GetShortName(HandlerModel handler)
    {
        var parts = handler.Method.Split('.');
        return string.Join(".", parts.Skip(parts.Length - 2)).Replace("global::", "");
    }
}
