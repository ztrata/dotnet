using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Tracing;
using Ztrata.Validation;

namespace Ztrata.Routing;

/// <summary>Used by the endpoints Ztrata generates. Not meant to be called from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class RouteBinding
{
    /// <summary>Lets traces of the request show which file handled it.</summary>
    public static void TraceFile(HttpContext context, string file) => RequestTracing.SetFile(context, file);

    public static string? GetRouteValue(HttpContext context, string name) =>
        context.Request.RouteValues[name] is { } value ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;

    public static string? GetQueryValue(HttpContext context, string name) =>
        context.Request.Query.TryGetValue(name, out var values) ? values.ToString() : null;

    public static string ParseString(string? raw, string name, ref string? error)
    {
        if (raw is null)
        {
            error ??= Missing(name);
        }

        return raw ?? "";
    }

    public static T Parse<T>(string? raw, string name, ref string? error)
        where T : IParsable<T>
    {
        if (string.IsNullOrEmpty(raw))
        {
            error ??= Missing(name);
            return default!;
        }

        if (!TryParse<T>(raw, out var value))
        {
            error ??= Invalid(name);
        }

        return value!;
    }

    public static T ParseEnum<T>(string? raw, string name, ref string? error)
        where T : struct, Enum
    {
        if (string.IsNullOrEmpty(raw))
        {
            error ??= Missing(name);
            return default;
        }

        if (!Enum.TryParse<T>(raw, ignoreCase: true, out var value))
        {
            error ??= Invalid(name);
        }

        return value;
    }

    public static Task RejectAsync(HttpContext context, string error) => RejectAsync(context, error, StatusCodes.Status400BadRequest);

    public static bool IsService<T>(IServiceProvider services) =>
        services.GetService<IServiceProviderIsService>()?.IsService(typeof(T)) ?? false;

    public static void EnsureSingleBody(string route, params ReadOnlySpan<bool> isService)
    {
        if (isService.Count(false) > 1)
        {
            throw new InvalidOperationException(
                $"{route} has more than one parameter that is not a registered service, but only one can be read from the request body. " +
                "Register the missing service, or mark it with [FromServices].");
        }
    }

    /// <summary>Reads the body as JSON. If that fails, the response has already been written.</summary>
    public static async ValueTask<(bool Success, T? Value)> ReadBodyAsync<T>(HttpContext context, bool isOptional)
    {
        var request = context.Request;
        if (request.ContentLength == 0 || context.Features.Get<IHttpRequestBodyDetectionFeature>() is { CanHaveBody: false })
        {
            return await MissingBodyAsync<T>(context, isOptional);
        }

        if (!request.HasJsonContentType())
        {
            await RejectAsync(context, "The request body must be JSON.", StatusCodes.Status415UnsupportedMediaType);
            return default;
        }

        var type = (JsonTypeInfo<T>)GetJsonOptions(context).GetTypeInfo(typeof(T));
        T? value;
        try
        {
            value = await request.ReadFromJsonAsync(type, context.RequestAborted);
        }
        catch (JsonException exception)
        {
            // The rest of the path can have a dictionary's keys in it, which are data from the request.
            // It has the name as the request wrote it, which can differ in case from the name of the property.
            var comparison = type.Options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (type.Properties.FirstOrDefault(property => IsWithin(exception.Path, property.Name, comparison)) is { } invalid)
            {
                RequestTracing.SetInvalid(context, [invalid.Name], FrozenSet<string>.Empty);
            }

            // A value of the wrong type, such as text in a number field, is an error about that field.
            if (exception.Path is ['$', '.', .. var field]
                && context.Features.Get<IValidationResponder>() is { } responder
                && await responder.TryRespondAsync(context, new Dictionary<string, string[]> { [field] = ["The value is not valid."] }))
            {
                return default;
            }

            var place = string.IsNullOrEmpty(exception.Path) ? "" : $" The problem is at '{exception.Path}'.";
            await RejectAsync(context, $"The request body could not be read as JSON.{place}");
            return default;
        }

        return value is null ? await MissingBodyAsync<T>(context, isOptional) : (true, value);
    }

    /// <summary>Writes what a handler returned: a result, text, or anything else as JSON.</summary>
    public static Task WriteAsync<T>(HttpContext context, T value)
    {
        switch (value)
        {
            case IResult result:
                return result.ExecuteAsync(context);
            case string text:
                context.Response.ContentType ??= "text/plain; charset=utf-8";
                return context.Response.WriteAsync(text, context.RequestAborted);
            case null when typeof(IResult).IsAssignableFrom(typeof(T)):
                throw new InvalidOperationException("The handler returned null instead of a result.");
            case null when typeof(T) == typeof(string):
                return Task.CompletedTask;
        }

        var options = GetJsonOptions(context);
        var declared = (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

        // Write the actual type when it differs, so a handler that returns a base type doesn't lose properties.
        if (value is not null
            && value.GetType() != declared.Type
            && declared.PolymorphismOptions is null
            && options.TryGetTypeInfo(value.GetType(), out var actual))
        {
            return context.Response.WriteAsJsonAsync(value, actual, cancellationToken: context.RequestAborted);
        }

        return context.Response.WriteAsJsonAsync(value, declared, cancellationToken: context.RequestAborted);
    }

    /// <summary>Whether a path such as <c>$.items[0].count</c> starts with a property.</summary>
    private static bool IsWithin(string? path, string property, StringComparison comparison) =>
        path is not null
        && path.StartsWith($"$.{property}", comparison)
        && (path.Length == property.Length + 2 || path[property.Length + 2] is '.' or '[');

    private static bool TryParse<T>(string raw, [MaybeNullWhen(false)] out T value)
        where T : IParsable<T>
    {
        // By default these convert to the server's time zone. ASP.NET Core uses UTC, so this does too.
        if (typeof(T) == typeof(DateTime))
        {
            const DateTimeStyles styles = DateTimeStyles.AdjustToUniversal | DateTimeStyles.AllowWhiteSpaces;
            var parsed = DateTime.TryParse(raw, CultureInfo.InvariantCulture, styles, out var date);
            value = (T)(object)date;
            return parsed;
        }

        if (typeof(T) == typeof(DateTimeOffset))
        {
            const DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces;
            var parsed = DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, styles, out var date);
            value = (T)(object)date;
            return parsed;
        }

        return T.TryParse(raw, CultureInfo.InvariantCulture, out value);
    }

    private static async ValueTask<(bool Success, T? Value)> MissingBodyAsync<T>(HttpContext context, bool isOptional)
    {
        if (!isOptional)
        {
            await RejectAsync(context, "A request body is required.");
        }

        return (isOptional, default);
    }

    internal static JsonSerializerOptions GetJsonOptions(HttpContext context)
    {
        var options = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        // Type information is only cached once the options are read-only.
        options.MakeReadOnly();
        return options;
    }

    private static Task RejectAsync(HttpContext context, string error, int statusCode) =>
        TypedResults.Problem(error, statusCode: statusCode).ExecuteAsync(context);

    private static string Missing(string name) => $"'{name}' is required.";

    private static string Invalid(string name) => $"'{name}' is not valid.";
}
