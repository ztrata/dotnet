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
            new([.. method.Parameters.Select(parameter => InspectParameter(parameter, acceptsBody))]),
            new([.. GetMetadata(method).Where(attribute => IsUsable(attribute, compilation)).Select(ToExpression)]),
            GetProblem(method, result, compilation));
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

        // Dropping an attribute could silently remove a rule such as [Authorize].
        return GetMetadata(method).FirstOrDefault(attribute => !IsUsable(attribute, compilation)) is { } hidden
            ? $"its [{hidden.AttributeClass!.Name}] attribute is not accessible to generated code"
            : null;
    }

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

    private static ParameterModel InspectParameter(IParameterSymbol parameter, bool acceptsBody)
    {
        var type = parameter.Type;
        var parsedType = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;
        var parser = GetParser(parsedType);
        var (source, bindingName, problem) = GetSource(parameter, parser, acceptsBody);

        var key = GetModelKey(parameter);
        if (key is not null && source == ParameterSource.Route)
        {
            // Its key is what gets parsed.
            problem = null;
        }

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
            parameter.IsOptional(),
            type.ToExpression(parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null),
            problem,
            key);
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

                // Without nullable annotations there is no telling, and a 404 is safer than an unexpected null.
                var isOptional = parameter.HasExplicitDefaultValue || parameter.Type.NullableAnnotation == NullableAnnotation.Annotated;
                var key = type.TypeArguments[1];
                var isUnscoped = parameter.GetAttributes().Any(static attribute =>
                    attribute.AttributeClass?.ToDisplayString(SymbolExtensions.MetadataFormat) == "Ztrata.Data.UnscopedAttribute");
                return new(parameter.Type.ToFullName(), key.ToFullName(), GetParser(key), GetConstraint(key), isOptional, isUnscoped);
            }
        }

        return null;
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
        method.ContainingType.GetAttributes().Concat(method.GetAttributes()).Where(static attribute =>
            attribute.AttributeClass is { TypeKind: not TypeKind.Error } type && !type.IsSystemType());

    private static bool IsUsable(AttributeData attribute, Compilation compilation) =>
        attribute.AttributeClass!.IsUsable(compilation)
        && attribute.AttributeConstructor is { } constructor
        && compilation.IsSymbolAccessibleWithin(constructor, compilation.Assembly);

    private static string ToExpression(AttributeData attribute)
    {
        var arguments = string.Join(", ", attribute.ConstructorArguments.Select(SymbolExtensions.ToExpression));
        var properties = string.Join(", ", attribute.NamedArguments.Select(static argument => $"{argument.Key} = {argument.Value.ToExpression()}"));
        return $"new {attribute.AttributeClass!.ToFullName()}({arguments}){(properties.Length == 0 ? "" : $" {{ {properties} }}")}";
    }
}
