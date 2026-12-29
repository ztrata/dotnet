using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Inertia;

/// <summary>A page: HTML on the first visit, and JSON from then on. Create one with <see cref="Inertia.Render"/>.</summary>
public sealed class InertiaResult : IResult
{
    private static readonly ActivitySource Source = new("Ztrata.Inertia");

    internal InertiaResult(string component, object? props)
    {
        Component = component;
        Props = props;
    }

    public string Component { get; }

    public object? Props { get; }

    public async Task ExecuteAsync(HttpContext context)
    {
        if (context.Features.Get<InertiaFeature>() is null)
        {
            throw new InvalidOperationException("Turn on Inertia to show pages, with builder.AddZtrata(options => options.UseInertia()).");
        }

        using var activity = Source.HasListeners() ? Source.StartActivity($"render {Component}") : null;
        activity?.SetTag("ztrata.inertia.component", Component);
        try
        {
            await RenderAsync(context, activity);
        }
        catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested)
        {
            // The message is left out, because it may contain personal data.
            activity?.SetTag("error.type", exception.GetType().FullName).SetStatus(ActivityStatusCode.Error);
            throw;
        }
    }

    private async Task RenderAsync(HttpContext context, Activity? activity)
    {
        var services = context.RequestServices;
        var options = services.GetRequiredService<IOptions<InertiaOptions>>().Value;
        var vite = services.GetRequiredService<Vite>();
        var errorCookie = services.GetRequiredService<ErrorCookie>();

        // The whole page is prepared first, so that an error in a prop is still a normal error response.
        var errors = errorCookie.Read(context);
        var page = await WritePageAsync(context, options, vite.GetVersion(), errors, activity);

        var response = context.Response;
        response.Headers.Append("Vary", InertiaHeaders.Inertia);
        if (context.Request.IsInertia())
        {
            errorCookie.Clear(context);
            response.Headers[InertiaHeaders.Inertia] = "true";
            response.ContentType = "application/json; charset=utf-8";
            await response.Body.WriteAsync(page, context.RequestAborted);
            return;
        }

        // In JSON, a '<' can only be inside a string. Escaping it keeps text from closing the script element.
        var json = Encoding.UTF8.GetString(page.Span).Replace("<", "\\u003C");
        var html = options.Document(new InertiaView(
            context,
            await vite.GetTagsAsync(context),
            $"""<div id="app"></div><script data-page="app" type="application/json">{json}</script>"""));

        errorCookie.Clear(context);
        response.ContentType = "text/html; charset=utf-8";
        await response.WriteAsync(html, context.RequestAborted);
    }

    private async Task<ReadOnlyMemory<byte>> WritePageAsync(
        HttpContext context, InertiaOptions options, string version, IReadOnlyDictionary<string, string> errors, Activity? activity)
    {
        var json = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        json.MakeReadOnly();

        var props = new Dictionary<string, (object? Value, Type Type)>();
        foreach (var share in options.Shared)
        {
            AddProps(props, await share(context), json);
        }

        AddProps(props, Props, json);
        props.Remove("errors");

        var filter = PropFilter.Create(context.Request, Component);
        var deferred = new Dictionary<string, List<string>>();

        using var stream = new MemoryStream();
        await using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = json.Encoder });
        writer.WriteStartObject();
        writer.WriteString("component", Component);

        writer.WriteStartObject("props");
        var start = writer.BytesCommitted + writer.BytesPending;
        WriteErrors(writer, errors, context.Request.Headers[InertiaHeaders.ErrorBag].ToString());
        foreach (var (name, (value, type)) in props)
        {
            var prop = value as InertiaProp;
            if (filter.Includes(name, prop?.Kind))
            {
                writer.WritePropertyName(name);
                await WriteValueAsync(
                    writer,
                    prop is null ? value : await prop.GetValueAsync(),
                    prop?.ValueType ?? type,
                    json,
                    context.RequestAborted);
            }
            else if (!filter.IsPartial && prop is { Kind: PropKind.Deferred, Group: { } group })
            {
                if (!deferred.TryGetValue(group, out var names))
                {
                    deferred[group] = names = [];
                }

                names.Add(name);
            }
        }

        writer.WriteEndObject();
        if (activity is not null)
        {
            // The opening brace came before the start.
            activity.SetTag("ztrata.inertia.partial", filter.IsPartial);
            activity.SetTag("ztrata.inertia.props.size", writer.BytesCommitted + writer.BytesPending - start + 1);
        }

        writer.WriteString("url", context.Request.GetEncodedPathAndQuery());
        writer.WriteString("version", version);

        if (deferred.Count > 0)
        {
            writer.WritePropertyName("deferredProps");
            JsonSerializer.Serialize(writer, deferred);
        }

        writer.WriteEndObject();
        await writer.FlushAsync(context.RequestAborted);
        return stream.GetBuffer().AsMemory(0, (int)stream.Length);
    }

    private static void WriteErrors(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> errors, string bag)
    {
        // A page with several forms names the one it sent, and expects its errors under that name.
        var isNested = bag.Length > 0 && errors.Count > 0;

        writer.WriteStartObject("errors");
        if (isNested)
        {
            writer.WriteStartObject(bag);
        }

        foreach (var (name, message) in errors)
        {
            writer.WriteString(name, message);
        }

        if (isNested)
        {
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    /// <summary>Adds the properties of an object, under the names they have in JSON.</summary>
    private static void AddProps(Dictionary<string, (object? Value, Type Type)> props, object? source, JsonSerializerOptions json)
    {
        if (source is null)
        {
            return;
        }

        if (source is IEnumerable<KeyValuePair<string, object?>> items)
        {
            foreach (var (name, value) in items)
            {
                props[name] = (value, typeof(object));
            }

            return;
        }

        var type = json.GetTypeInfo(source.GetType());
        if (type.Kind != System.Text.Json.Serialization.Metadata.JsonTypeInfoKind.Object)
        {
            throw new InvalidOperationException(
                $"A page's props must be an object or a Dictionary<string, object?>, not '{source.GetType()}'.");
        }

        foreach (var property in type.Properties)
        {
            if (property.Get is { } get
                && get(source) is var value
                && property.ShouldSerialize?.Invoke(source, value) != false)
            {
                props[property.Name] = (value, property.PropertyType);
            }
        }
    }

    /// <summary>Writes a value like a route does: as its actual type, unless its declared type is polymorphic.</summary>
    private static async Task WriteValueAsync(
        Utf8JsonWriter writer, object? value, Type type, JsonSerializerOptions json, CancellationToken cancellationToken)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        var info = json.GetTypeInfo(type);
        if (value.GetType() != type && info.PolymorphismOptions is null && json.TryGetTypeInfo(value.GetType(), out var actual))
        {
            info = actual;
        }

        // Only the async method can write an IAsyncEnumerable, which includes EF Core queries.
        using var stream = new MemoryStream();
        await JsonSerializer.SerializeAsync(stream, value, info, cancellationToken);
        writer.WriteRawValue(stream.GetBuffer().AsSpan(0, (int)stream.Length), skipInputValidation: true);
    }
}
