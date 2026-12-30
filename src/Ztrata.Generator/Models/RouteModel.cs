namespace Ztrata.Generator.Models;

/// <summary>Where a handler parameter gets its value.</summary>
internal enum ParameterSource
{
    /// <summary>The route if the file path has a segment with this name, otherwise the query string.</summary>
    RouteOrQuery,
    Route,
    Query,
    Body,
    Service,

    /// <summary>A service if one is registered when the app starts, otherwise the request body.</summary>
    ServiceOrBody,
    HttpContext,
    HttpRequest,
    HttpResponse,
    User,
    RequestAborted,

    /// <summary>The model of the user who is signed in.</summary>
    CurrentUser,
}

/// <summary>How a route or query value is turned into the parameter's type.</summary>
internal enum ParameterParser
{
    None,
    String,
    Enum,
    Parsable,
}

/// <param name="Name">The parameter's name in code.</param>
/// <param name="BindingName">The name to look up in the route or query string. Empty if an attribute rules both out.</param>
/// <param name="Type">The declared type.</param>
/// <param name="ParsedType">The declared type without <c>Nullable&lt;T&gt;</c>.</param>
/// <param name="Constraint">The route constraint for the type, if there is one.</param>
/// <param name="Fallback">The C# expression to use when an optional value is missing.</param>
/// <param name="Problem">Why the parameter can't be bound, if it can't.</param>
/// <param name="Key">How to read the key of a database model. Null for any other type.</param>
/// <param name="Validation">The rules to check the value against, if there are any.</param>
internal sealed record ParameterModel(
    string Name,
    string BindingName,
    string Type,
    string ParsedType,
    ParameterSource Source,
    ParameterParser Parser,
    string? Constraint,
    bool IsOptional,
    string Fallback,
    string? Problem,
    ModelKey? Key,
    ParameterValidation? Validation);

/// <summary>The key of a <c>Ztrata.Data</c> model, which is what the URL holds in place of the model.</summary>
/// <param name="ModelType">The model's type, without a nullable annotation.</param>
/// <param name="IsOptional">Whether the handler accepts null when there is no such model.</param>
/// <param name="IsUnscoped">Whether the model may belong to another one than the path says.</param>
/// <param name="Position">Which segment of the path holds the key, once that is known.</param>
internal sealed record ModelKey(
    string ModelType,
    string Type,
    ParameterParser Parser,
    string? Constraint,
    bool IsOptional,
    bool IsUnscoped,
    int Position = -1);

/// <summary>A verb method in a route class, or the class itself if it is a health route.</summary>
/// <param name="Method">The fully qualified method to call.</param>
/// <param name="Attributes">C# expressions that create the attributes to add as endpoint metadata.</param>
/// <param name="HealthRoute">A C# expression that creates the <c>[HealthChecks]</c> attribute. Null for a method.</param>
internal sealed record HandlerModel(
    string Verb,
    string Method,
    bool IsAwaitable,
    bool HasResult,
    EquatableArray<ParameterModel> Parameters,
    EquatableArray<string> Attributes,
    string? Problem,
    string? HealthRoute = null);

/// <summary>A handler and its place in the source.</summary>
internal sealed record LocatedHandler(HandlerModel Handler, LocationModel Location, EquatableArray<LocationModel> ParameterLocations);

/// <summary>What was found in one file, before its URL is known.</summary>
internal sealed record RouteFile(string FilePath, EquatableArray<LocatedHandler> Handlers, DiagnosticModel? Diagnostic);

/// <summary>An endpoint to map.</summary>
internal sealed record RouteModel(string File, string Pattern, HandlerModel Handler);

/// <param name="MatchKey">Equal for two routes that would match the same requests.</param>
internal sealed record LocatedRoute(RouteModel Route, string MatchKey, LocationModel Location);

/// <summary>The endpoints in one file.</summary>
internal sealed record ResolvedRouteFile(EquatableArray<LocatedRoute> Routes, EquatableArray<DiagnosticModel> Diagnostics);
