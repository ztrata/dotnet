using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Ztrata.Routing;
using Ztrata.Tracing;

namespace Ztrata.Validation;

/// <summary>Used by the endpoints Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ValidationRun(HttpContext context)
{
    private readonly Dictionary<string, List<string>> _errors = [];

    /// <summary>The paths whose items may have keys from the request, which traces leave out.</summary>
    private readonly HashSet<string> _keyed = new(StringComparer.Ordinal);

    private readonly HashSet<object> _visited = new(ReferenceEqualityComparer.Instance);
    private readonly JsonNamingPolicy? _naming = RouteBinding.GetJsonOptions(context).PropertyNamingPolicy;

    public IServiceProvider Services => context.RequestServices;

    public CancellationToken CancellationToken => context.RequestAborted;

    public int ErrorCount { get; private set; }

    /// <summary>Returns false if the object was already checked, which happens when objects refer to each other.</summary>
    public bool Enter<T>(T value)
        where T : notnull =>
        typeof(T).IsValueType || _visited.Add(value);

    /// <summary>Adds a property to a path, using the name it has in JSON.</summary>
    public string Join(string path, string property, string? jsonName = null)
    {
        var name = jsonName ?? _naming?.ConvertName(property) ?? property;
        return path.Length == 0 ? name : $"{path}.{name}";
    }

    /// <summary>Adds the key of a dictionary's item to a path.</summary>
    public string JoinKey<TKey>(string path, TKey key)
    {
        _keyed.Add(path);
        return $"{path}[{key}]";
    }

    /// <summary>Checks a single value.</summary>
    /// <param name="owner">The object that has the value as a property, or null for a parameter.</param>
    public void Check(object? value, object? owner, string path, string member, string displayName, ValidationAttribute[] rules)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateValue(value!, CreateContext(owner ?? value ?? this, member, displayName), results, rules);
        foreach (var result in results)
        {
            Add(path, result.ErrorMessage);
        }
    }

    /// <summary>Checks the rules on a type itself.</summary>
    public void CheckObject(object value, string path, ValidationAttribute[] rules, Func<string, string?>? getJsonName)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateValue(value, CreateContext(value, null, value.GetType().Name), results, rules);
        Add(results, path, getJsonName);
    }

    public void CheckObject(IValidatableObject value, string path, Func<string, string?>? getJsonName) =>
        Add(value.Validate(CreateContext(value, null, value.GetType().Name)), path, getJsonName);

    public void Add(ValidationErrors errors, string path, Func<string, string?>? getJsonName)
    {
        foreach (var (property, message) in errors.Items)
        {
            if (property.Length == 0)
            {
                Add(path, message);
            }
            else
            {
                AddMember(path, property, getJsonName, message);
            }
        }
    }

    /// <summary>If there are any errors, writes a 400 response, or what the responder makes of them, and returns true.</summary>
    public async ValueTask<bool> RejectAsync()
    {
        if (ErrorCount == 0)
        {
            return false;
        }

        RequestTracing.SetInvalid(context, _errors.Keys, _keyed);
        var errors = _errors.ToDictionary(static error => error.Key, static error => error.Value.ToArray());
        if (context.Features.Get<IValidationResponder>() is not { } responder || !await responder.TryRespondAsync(context, errors))
        {
            await TypedResults.ValidationProblem(errors).ExecuteAsync(context);
        }

        return true;
    }

    private void Add(IEnumerable<ValidationResult> results, string path, Func<string, string?>? getJsonName)
    {
        foreach (var result in results.Where(static result => result != ValidationResult.Success))
        {
            var members = result.MemberNames.ToArray();
            foreach (var member in members)
            {
                AddMember(path, member, getJsonName, result.ErrorMessage);
            }

            if (members.Length == 0)
            {
                Add(path, result.ErrorMessage);
            }
        }
    }

    /// <summary>Adds an error about a member that the app has named itself.</summary>
    private void AddMember(string path, string member, Func<string, string?>? getJsonName, string? message)
    {
        var full = Join(path, member, getJsonName?.Invoke(member));

        // The app can name an item too, such as "Named[key]", and only the app knows whether that is a key.
        if (full.IndexOf('[', path.Length) is >= 0 and var start)
        {
            _keyed.Add(full[..start]);
        }

        Add(full, message);
    }

    private void Add(string path, string? message)
    {
        if (!_errors.TryGetValue(path, out var messages))
        {
            _errors[path] = messages = [];
        }

        messages.Add(message ?? "The value is not valid.");
        ErrorCount++;
    }

    private ValidationContext CreateContext(object instance, string? member, string displayName) =>
        new(instance, displayName, Services, items: null) { MemberName = member };
}
