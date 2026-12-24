using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Ztrata.Generator.Models;

namespace Ztrata.Generator.Pipelines;

/// <summary>Finds the validation rules on a parameter, and on every type within a request body.</summary>
internal sealed class ValidationInspector
{
    public const string ErrorsVariable = "errors";

    private const string Annotations = "System.ComponentModel.DataAnnotations.";
    private const string Services = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions";

    private readonly Compilation _compilation;
    private readonly Dictionary<string, ValidatorModel?> _validators = new(StringComparer.Ordinal);
    private string? _problem;

    private ValidationInspector(Compilation compilation) => _compilation = compilation;

    /// <summary>Returns null if there is nothing to check.</summary>
    public static ParameterValidation? Inspect(IParameterSymbol parameter, string name, bool isBody, Compilation compilation, out string? problem)
    {
        var inspector = new ValidationInspector(compilation);
        var attributes = parameter.GetAttributes();
        var rules = inspector.GetRules(attributes, $"'{parameter.Name}'");
        var type = isBody ? inspector.Visit(parameter.Type) : null;
        var validators = inspector.GetUseful();

        problem = inspector._problem;
        return rules.Any() || validators.Any(validator => validator.Type == type)
            ? new(GetDisplayName(attributes, name), rules, validators)
            : null;
    }

    /// <summary>Leaves out types without rules, unless there is a type within them that has some.</summary>
    private EquatableArray<ValidatorModel> GetUseful()
    {
        var all = _validators.Values.OfType<ValidatorModel>().ToArray();
        var useful = new HashSet<string>(StringComparer.Ordinal);
        bool IsUseful(string? type) => type is not null && useful.Contains(type);

        int before;
        do
        {
            before = useful.Count;
            foreach (var validator in all)
            {
                if (validator.Rules.Any()
                    || validator.IsValidatableObject
                    || validator.ValidateArguments is not null
                    || IsUseful(validator.ItemType)
                    || validator.DerivedTypes.Any(IsUseful)
                    || validator.Properties.Any(property => property.Rules.Any() || IsUseful(property.ValueType)))
                {
                    useful.Add(validator.Type);
                }
            }
        }
        while (useful.Count > before);

        return new([.. all
            .Where(validator => useful.Contains(validator.Type))
            .Select(validator => validator with
            {
                DerivedTypes = new([.. validator.DerivedTypes.Where(IsUseful)]),
                Properties = new([.. validator.Properties
                    .Select(property => property with { ValueType = IsUseful(property.ValueType) ? property.ValueType : null })
                    .Where(static property => property.Rules.Any() || property.ValueType is not null || property.JsonName is not null)]),
            })]);
    }

    /// <summary>Returns the name the type is checked as, or null if it can't have rules.</summary>
    private string? Visit(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        if (type.IsRefLikeType
            || type.SpecialType == SpecialType.System_String
            || type.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface or TypeKind.Array))
        {
            return null;
        }

        var name = type.ToFullName();
        if (_validators.TryGetValue(name, out var known))
        {
            return known is null ? null : name;
        }

        var enumerable = GetEnumerable(type);
        if (enumerable is null && (type is not INamedTypeSymbol || IsFrameworkType(type)))
        {
            _validators[name] = null;
            return null;
        }

        // Added before looking inside, so types that contain themselves don't go on forever.
        var validator = new ValidatorModel(name, null, null, false, false, default, default, default, false, null);
        _validators[name] = validator;
        _validators[name] = enumerable is null ? InspectObject((INamedTypeSymbol)type, validator) : InspectCollection(type, enumerable, validator);
        return name;
    }

    private ValidatorModel InspectCollection(ITypeSymbol type, INamedTypeSymbol enumerable, ValidatorModel validator)
    {
        var item = enumerable.TypeArguments[0];
        var isDictionary = item.ToDisplayString(SymbolExtensions.MetadataFormat) == "System.Collections.Generic.KeyValuePair";
        return validator with
        {
            ItemType = Visit(isDictionary ? ((INamedTypeSymbol)item).TypeArguments[1] : item),
            Enumerable = enumerable.ToFullName(),
            IsDictionary = isDictionary,
            IsImmutableArray = type.ToDisplayString(SymbolExtensions.MetadataFormat) == "System.Collections.Immutable.ImmutableArray",
        };
    }

    private ValidatorModel InspectObject(INamedTypeSymbol type, ValidatorModel validator)
    {
        var properties = new List<ValidatedProperty>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var typeRules = new List<AttributeData>();
        for (var current = type; current is not null && !IsFrameworkType(current); current = current.BaseType)
        {
            typeRules.AddRange(current.GetAttributes());
            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                if (property is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public }
                    && !property.Type.IsRefLikeType
                    && seen.Add(property.Name))
                {
                    properties.Add(InspectProperty(property));
                }
            }
        }

        var derived = type.GetAttributes()
            .Where(static attribute => Is(attribute, "System.Text.Json.Serialization.JsonDerivedTypeAttribute"))
            .Select(static attribute => attribute.ConstructorArguments.FirstOrDefault().Value)
            .OfType<ITypeSymbol>()
            .Where(candidate => !SymbolEqualityComparer.Default.Equals(candidate, type))
            .Select(Visit)
            .OfType<string>();

        return validator with
        {
            Properties = new([.. properties]),
            Rules = GetRules(typeRules, $"'{type.Name}'"),
            DerivedTypes = new([.. derived]),
            IsValidatableObject = type.AllInterfaces.Any(static contract => contract.ToDisplayString() == Annotations + "IValidatableObject"),
            ValidateArguments = type.AllInterfaces.Any(static contract => contract.ToDisplayString() == "Ztrata.Validation.IShouldValidate")
                ? GetValidateArguments(type)
                : null,
        };
    }

    private ValidatedProperty InspectProperty(IPropertySymbol property)
    {
        var attributes = GetAttributes(property);
        var jsonName = attributes
            .FirstOrDefault(static attribute => Is(attribute, "System.Text.Json.Serialization.JsonPropertyNameAttribute"))
            ?.ConstructorArguments.FirstOrDefault().Value as string;

        // What isn't in the JSON has nothing to look into. Rules on the property itself still count.
        var isIgnored = attributes.Any(static attribute =>
            Is(attribute, "System.Text.Json.Serialization.JsonIgnoreAttribute") && attribute.NamedArguments.IsEmpty);

        return new(
            property.Name,
            jsonName,
            GetDisplayName(attributes, property.Name),
            GetRules(attributes, $"'{property.ContainingType.Name}.{property.Name}'"),
            isIgnored ? null : Visit(property.Type));
    }

    /// <summary>Includes attributes on the properties it overrides, and on the parameter it comes from in a record.</summary>
    private static List<AttributeData> GetAttributes(IPropertySymbol property)
    {
        var attributes = new List<AttributeData>();
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            var own = current.GetAttributes().ToList();
            if (current.ContainingType.IsRecord)
            {
                own.AddRange(current.ContainingType.InstanceConstructors
                    .SelectMany(static constructor => constructor.Parameters)
                    .Where(parameter => parameter.Name == current.Name)
                    .SelectMany(static parameter => parameter.GetAttributes()));
            }

            // An override can replace an attribute by using it again.
            attributes.AddRange(own.Where(attribute => !attributes.Any(other =>
                SymbolEqualityComparer.Default.Equals(other.AttributeClass, attribute.AttributeClass) && !own.Contains(other))).ToArray());
        }

        return attributes;
    }

    private EquatableArray<string> GetRules(IEnumerable<AttributeData> attributes, string owner)
    {
        var rules = new List<string>();
        foreach (var attribute in attributes.Where(static attribute => IsRule(attribute.AttributeClass)))
        {
            // Dropping a rule would let bad data through without anyone noticing.
            if (!attribute.IsUsable(_compilation))
            {
                _problem ??= $"the [{attribute.AttributeClass!.Name}] attribute on {owner} is not accessible to generated code";
                continue;
            }

            rules.Add(attribute.ToExpression());
        }

        return new([.. rules]);
    }

    private EquatableArray<string>? GetValidateArguments(INamedTypeSymbol type)
    {
        const string name = "ValidateAsync";
        var method = QueuePipeline.FindMethod(type, name, _compilation, out var problem);
        if (method is null)
        {
            problem = $"it has no {name} method";
        }

        var arguments = new List<string>();
        foreach (var parameter in problem is null ? method!.Parameters : [])
        {
            var typeName = parameter.Type.ToDisplayString(SymbolExtensions.MetadataFormat);
            if (parameter.RefKind != RefKind.None || !(typeName == "System.Threading.CancellationToken" || IsService(parameter.Type)))
            {
                problem = $"the '{parameter.Name}' parameter of its {name} method is not a service";
                break;
            }

            arguments.Add(typeName switch
            {
                "System.Threading.CancellationToken" => "run.CancellationToken",
                "Ztrata.Validation.ValidationErrors" => ErrorsVariable,
                _ => $"{Services}.{(parameter.IsOptional() ? "GetService" : "GetRequiredService")}<{parameter.Type.ToFullName()}>(run.Services)",
            });
        }

        if (problem is null && !arguments.Contains(ErrorsVariable))
        {
            problem = $"its {name} method has no ValidationErrors parameter to add errors to";
        }

        if (problem is not null)
        {
            _problem ??= $"'{type.Name}' cannot be validated: {problem}";
        }

        return new([.. arguments]);
    }

    private static bool IsService(ITypeSymbol type) => type.IsReferenceType && type.SpecialType != SpecialType.System_String;

    /// <summary>A C# expression for the name to show in messages.</summary>
    private static string GetDisplayName(IEnumerable<AttributeData> attributes, string name)
    {
        var fallback = SymbolDisplay.FormatLiteral(name, quote: true);
        foreach (var attribute in attributes)
        {
            // Asking the attribute lets it look the name up in a resource file.
            if (Is(attribute, Annotations + "DisplayAttribute"))
            {
                return $"({attribute.ToExpression()}.GetName() ?? {fallback})";
            }

            if (Is(attribute, "System.ComponentModel.DisplayNameAttribute") && attribute.ConstructorArguments.FirstOrDefault().Value is string text)
            {
                return SymbolDisplay.FormatLiteral(text, quote: true);
            }
        }

        return fallback;
    }

    private static INamedTypeSymbol? GetEnumerable(ITypeSymbol type)
    {
        static bool IsEnumerable(ITypeSymbol type) => type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T;
        return IsEnumerable(type) ? (INamedTypeSymbol)type : type.AllInterfaces.FirstOrDefault(IsEnumerable);
    }

    private static bool IsFrameworkType(ITypeSymbol type)
    {
        var root = type.ContainingNamespace;
        while (root?.ContainingNamespace is { IsGlobalNamespace: false } parent)
        {
            root = parent;
        }

        return root?.Name is "System" or "Microsoft";
    }

    private static bool IsRule(INamedTypeSymbol? type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == Annotations + "ValidationAttribute")
            {
                return true;
            }
        }

        return false;
    }

    private static bool Is(AttributeData attribute, string name) => attribute.AttributeClass?.ToDisplayString(SymbolExtensions.MetadataFormat) == name;
}
