using Microsoft.CodeAnalysis;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Works out how to call a verb method.</summary>
internal static class HandlerInspector
{
    public const string CannotParse = "its type cannot be read from a URL";

    public static HandlerModel Inspect(IMethodSymbol method, Compilation compilation)
    {
        var acceptsBody = method.Name is "Post" or "Put" or "Patch";
        var (isAwaitable, result) = GetResult(method.ReturnType);

        return new(
            method.Name.ToUpperInvariant(),
            $"{method.ContainingType.ToFullName()}.{method.Name}",
            isAwaitable,
            result is not null,
            new([.. method.Parameters.Select(parameter => InspectParameter(parameter, acceptsBody, compilation))]),
            new([.. GetMetadata(method).Where(attribute => attribute.IsUsable(compilation)).Select(static attribute => attribute.ToExpression())]),
            GetProblem(method, result, compilation));
    }

    public static AttributeData? FindHealthRoute(INamedTypeSymbol type) => type.GetAttributes().FirstOrDefault(static attribute =>
        attribute.AttributeClass?.ToDisplayString(SymbolExtensions.MetadataFormat) == "Ztrata.Health.HealthChecksAttribute");

    /// <summary>Works out what a class with <c>[HealthChecks]</c> responds with.</summary>
    public static HandlerModel InspectHealthRoute(INamedTypeSymbol type, AttributeData healthRoute, bool hasMethods, Compilation compilation)
    {
        var metadata = GetMetadata(type).Where(attribute => !ReferenceEquals(attribute, healthRoute)).ToArray();
        return new(
            "GET",
            type.ToFullName(),
            IsAwaitable: true,
            HasResult: false,
            default,
            new([.. metadata.Where(attribute => attribute.IsUsable(compilation)).Select(static attribute => attribute.ToExpression())]),
            GetHealthRouteProblem(type, healthRoute, hasMethods, compilation) ?? GetHiddenAttribute(metadata, compilation),
            healthRoute.ToExpression());
    }

    private static string? GetHealthRouteProblem(INamedTypeSymbol type, AttributeData healthRoute, bool hasMethods, Compilation compilation)
    {
        if (!type.IsUsable(compilation))
        {
            return "it is not accessible to generated code; make it internal or public";
        }

        if (type.IsGenericType)
        {
            return "it is generic";
        }

        if (hasMethods)
        {
            return "it also has methods that handle requests; move those to another file";
        }

        var checks = healthRoute.ConstructorArguments.FirstOrDefault();
        var except = healthRoute.NamedArguments.FirstOrDefault(static argument => argument.Key == "Except").Value;
        if (IsNull(checks) || IsNull(except))
        {
            return "its list of health checks is null";
        }

        var names = GetValues(checks);
        var excluded = GetValues(except);
        if (names.Length > 0 && excluded.Length > 0)
        {
            return "it has both health checks to run and to leave out; keep only one";
        }

        return names.Concat(excluded).Any(static name => string.IsNullOrWhiteSpace(name.Value as string))
            ? "the name of a health check is empty"
            : null;

        // A list that was left out has no kind.
        static bool IsNull(TypedConstant list) => list is { Kind: TypedConstantKind.Array, IsNull: true };
        static TypedConstant[] GetValues(TypedConstant list) => list.Kind == TypedConstantKind.Array ? [.. list.Values] : [];
    }

    private static string? GetProblem(IMethodSymbol method, ITypeSymbol? result, Compilation compilation)
    {
        if (!method.ContainingType.IsUsable(compilation))
        {
            return "its class is not accessible to generated code; make it internal or public";
        }

        if (method.IsGenericMethod || method.ContainingType.IsGenericType)
        {
            return "it is generic";
        }

        if (method.ReturnsByRef || method.ReturnsByRefReadonly || result is { IsRefLikeType: true })
        {
            return "it returns a reference";
        }

        return GetHiddenAttribute(GetMetadata(method), compilation);
    }

    /// <summary>Dropping an attribute could silently remove a rule such as [Authorize].</summary>
    private static string? GetHiddenAttribute(IEnumerable<AttributeData> metadata, Compilation compilation) =>
        metadata.FirstOrDefault(attribute => !attribute.IsUsable(compilation)) is { } hidden
            ? $"its [{hidden.AttributeClass!.Name}] attribute is not accessible to generated code"
            : null;

    /// <summary>Unwraps tasks. The result is null when there is nothing to write to the response.</summary>
    private static (bool IsAwaitable, ITypeSymbol? Result) GetResult(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_Void)
        {
            return (false, null);
        }

        return type.IsTask()
            ? (true, ((INamedTypeSymbol)type).TypeArguments.FirstOrDefault())
            : (false, type);
    }

    private static ParameterModel InspectParameter(IParameterSymbol parameter, bool acceptsBody, Compilation compilation)
    {
        var type = parameter.Type;
        var parsedType = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;
        var parser = GetParser(parsedType);
        var (source, bindingName, problem) = GetSource(parameter, parser, acceptsBody);

        // Who is signed in decides which user this is, and not a key in the path.
        var key = source == ParameterSource.CurrentUser ? null : GetModelKey(parameter);
        if (key is not null && source == ParameterSource.Route)
        {
            // Its key is what gets parsed.
            problem = null;
        }

        var isBody = source is ParameterSource.Body or ParameterSource.ServiceOrBody;
        var validation = ValidationInspector.Inspect(parameter, bindingName ?? parameter.Name, isBody, compilation, out var validationProblem);
        if (validation is not null && key is null && !isBody && source is not (ParameterSource.RouteOrQuery or ParameterSource.Route or ParameterSource.Query))
        {
            validationProblem = "it has a validation rule, but its value does not come from the request";
        }

        problem ??= validationProblem;

        if (parameter.RefKind != RefKind.None)
        {
            problem = "it is passed by reference";
        }
        else if (type.IsRefLikeType || type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
        {
            problem = "its type cannot be used in an async method";
        }

        return new(
            parameter.Name,
            bindingName ?? parameter.Name,
            type.ToFullName(),
            parsedType.ToFullName(),
            source,
            parser,
            GetConstraint(parsedType),
            source == ParameterSource.CurrentUser ? AcceptsNull(parameter) : parameter.IsOptional(),
            type.ToExpression(parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null),
            problem,
            key,
            validation);
    }

    /// <summary>Finds the key type if the parameter inherits from <c>Ztrata.Data.Model&lt;TSelf, TKey&gt;</c>.</summary>
    private static ModelKey? GetModelKey(IParameterSymbol parameter)
    {
        for (var type = parameter.Type.BaseType; type is not null; type = type.BaseType)
        {
            if (type.TypeArguments.Length == 2 && type.ToDisplayString(SymbolExtensions.MetadataFormat) == "Ztrata.Data.Model")
            {
                // The model that is looked up is TSelf, so a class derived from it can't be bound.
                if (!SymbolEqualityComparer.Default.Equals(type.TypeArguments[0], parameter.Type))
                {
                    return null;
                }

                var isOptional = AcceptsNull(parameter);
                var key = type.TypeArguments[1];
                var isUnscoped = parameter.GetAttributes().Any(static attribute =>
                    attribute.AttributeClass?.ToDisplayString(SymbolExtensions.MetadataFormat) == "Ztrata.Data.UnscopedAttribute");
                return new(parameter.Type.ToFullName(), key.ToFullName(), GetParser(key), GetConstraint(key), isOptional, isUnscoped);
            }
        }

        return null;
    }

    /// <summary>Without nullable annotations there is no telling, and an error response is safer than an unexpected null.</summary>
    private static bool AcceptsNull(IParameterSymbol parameter) =>
        parameter.HasExplicitDefaultValue || parameter.Type.NullableAnnotation == NullableAnnotation.Annotated;

    /// <summary>Whether the type is <c>TSelf</c> of <c>Ztrata.Authentication.Authenticatable&lt;TSelf, TKey&gt;</c>.</summary>
    private static bool IsAuthenticatable(ITypeSymbol type)
    {
        for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
        {
            if (parent.TypeArguments.Length == 2 && parent.ToDisplayString(SymbolExtensions.MetadataFormat) == "Ztrata.Authentication.Authenticatable")
            {
                return SymbolEqualityComparer.Default.Equals(parent.TypeArguments[0], type);
            }
        }

        return false;
    }

    private static (ParameterSource Source, string? BindingName, string? Problem) GetSource(
        IParameterSymbol parameter,
        ParameterParser parser,
        bool acceptsBody)
    {
        foreach (var attribute in parameter.GetAttributes())
        {
            var name = attribute.NamedArguments.FirstOrDefault(static argument => argument.Key == "Name").Value.Value as string;
            switch (attribute.AttributeClass?.ToDisplayString(SymbolExtensions.MetadataFormat))
            {
                case "Microsoft.AspNetCore.Mvc.FromRouteAttribute":
                    return (ParameterSource.Route, name, parser == ParameterParser.None ? CannotParse : null);
                case "Microsoft.AspNetCore.Mvc.FromQueryAttribute":
                    return (ParameterSource.Query, name, parser == ParameterParser.None ? CannotParse : null);
                case "Microsoft.AspNetCore.Mvc.FromBodyAttribute":
                    return (ParameterSource.Body, "", null);
                case "Microsoft.AspNetCore.Mvc.FromServicesAttribute":
                    return (ParameterSource.Service, "", null);
                case "Ztrata.Authentication.CurrentUserAttribute":
                    return (ParameterSource.CurrentUser, "", IsAuthenticatable(parameter.Type) ? null : "[CurrentUser] needs a model that inherits from Authenticatable");
                case "Microsoft.AspNetCore.Mvc.FromHeaderAttribute"
                    or "Microsoft.AspNetCore.Mvc.FromFormAttribute"
                    or "Microsoft.AspNetCore.Http.AsParametersAttribute"
                    or "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute":
                    return (ParameterSource.Service, null, $"[{attribute.AttributeClass.Name.Replace("Attribute", "")}] is not supported yet");
            }
        }

        switch (parameter.Type.ToDisplayString(SymbolExtensions.MetadataFormat))
        {
            case "Microsoft.AspNetCore.Http.HttpContext":
                return (ParameterSource.HttpContext, null, null);
            case "Microsoft.AspNetCore.Http.HttpRequest":
                return (ParameterSource.HttpRequest, null, null);
            case "Microsoft.AspNetCore.Http.HttpResponse":
                return (ParameterSource.HttpResponse, null, null);
            case "System.Security.Claims.ClaimsPrincipal":
                return (ParameterSource.User, null, null);
            case "System.Threading.CancellationToken":
                return (ParameterSource.RequestAborted, null, null);
            case "Microsoft.AspNetCore.Http.IFormFile"
                or "Microsoft.AspNetCore.Http.IFormFileCollection"
                or "Microsoft.AspNetCore.Http.IFormCollection"
                or "System.IO.Stream"
                or "System.IO.Pipelines.PipeReader":
                return (ParameterSource.Service, null, "forms, files and raw bodies are not supported yet; use HttpRequest instead");
        }

        if (parser != ParameterParser.None)
        {
            return (ParameterSource.RouteOrQuery, null, null);
        }

        if (!acceptsBody)
        {
            return parameter.Type is IArrayTypeSymbol
                ? (ParameterSource.Service, null, "arrays cannot be read from a URL yet")
                : (ParameterSource.Service, null, null);
        }

        // An interface can't be created from JSON, unless it is a collection such as IReadOnlyList<T>.
        var isService = ServicePipeline.IsService(parameter.Type)
            || (parameter.Type.TypeKind == TypeKind.Interface && !parameter.Type.IsSystemType());
        return (isService ? ParameterSource.Service : ParameterSource.ServiceOrBody, null, null);
    }

    private static ParameterParser GetParser(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String)
        {
            return ParameterParser.String;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return ParameterParser.Enum;
        }

        var isParsable = type.AllInterfaces.Any(contract =>
            contract.Name == "IParsable"
            && contract.IsSystemType()
            && SymbolEqualityComparer.Default.Equals(contract.TypeArguments.FirstOrDefault(), type));
        return isParsable ? ParameterParser.Parsable : ParameterParser.None;
    }

    private static string? GetConstraint(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_Boolean => "bool",
        SpecialType.System_Int32 => "int",
        SpecialType.System_Int64 => "long",
        SpecialType.System_Single => "float",
        SpecialType.System_Double => "double",
        SpecialType.System_Decimal => "decimal",
        SpecialType.System_DateTime => "datetime",
        _ => type.ToDisplayString(SymbolExtensions.MetadataFormat) == "System.Guid" ? "guid" : null,
    };

    /// <summary>Attributes on the class come first, so those on the method take precedence.</summary>
    private static IEnumerable<AttributeData> GetMetadata(IMethodSymbol method) =>
        GetMetadata(method.ContainingType).Concat(GetMetadata((ISymbol)method));

    private static IEnumerable<AttributeData> GetMetadata(ISymbol symbol) =>
        symbol.GetAttributes().Where(static attribute =>
            attribute.AttributeClass is { TypeKind: not TypeKind.Error } type && !type.IsSystemType());
}
