using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Ztrata.Validation;

namespace Ztrata.Inertia;

/// <summary>
/// Sends a form that isn't valid back to its page. The errors go in an encrypted cookie that the page then reads,
/// so that this works without a session.
/// </summary>
internal sealed partial class ErrorCookie(IDataProtectionProvider protection) : IValidationResponder
{
    private const string Name = "ztrata.errors";

    /// <summary>Browsers drop cookies over 4096 bytes, and encryption makes the errors about a third longer.</summary>
    private const int MaxBytes = 2700;

    private readonly IDataProtector _protector = protection.CreateProtector("Ztrata.Inertia.Errors");

    public ValueTask<bool> TryRespondAsync(HttpContext context, IReadOnlyDictionary<string, string[]> errors)
    {
        var request = context.Request;
        var page = GetPreviousPage(request);

        // The page being visited is itself what isn't valid, so going back to it would never end.
        if (HttpMethods.IsGet(request.Method) && (page is null || page == request.GetEncodedUrl()))
        {
            return ValueTask.FromResult(false);
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(Shorten(errors));
        context.Response.Cookies.Append(Name, Convert.ToBase64String(_protector.Protect(json)), CreateOptions(request));
        context.Response.StatusCode = StatusCodes.Status303SeeOther;
        context.Response.Headers.Location = page ?? $"{request.PathBase.ToUriComponent()}/";
        return ValueTask.FromResult(true);
    }

    /// <summary>The errors from the request before this one, if any.</summary>
    public IReadOnlyDictionary<string, string> Read(HttpContext context)
    {
        if (context.Request.Cookies[Name] is { Length: > 0 } cookie && !context.Request.IsPrefetch())
        {
            try
            {
                var json = _protector.Unprotect(Convert.FromBase64String(cookie));
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            }
            catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException)
            {
                // It was changed, or the keys were. Losing the messages is better than failing the page.
            }
        }

        return new Dictionary<string, string>();
    }

    /// <summary>Makes sure the errors are only shown once.</summary>
    public void Clear(HttpContext context)
    {
        if (context.Request.Cookies.ContainsKey(Name) && !context.Request.IsPrefetch())
        {
            context.Response.Cookies.Delete(Name, CreateOptions(context.Request));
        }
    }

    /// <summary>The page the request came from, if that is part of this app.</summary>
    private static string? GetPreviousPage(HttpRequest request) =>
        Uri.TryCreate(request.Headers.Referer.ToString(), UriKind.Absolute, out var page)
        && (page.Scheme == Uri.UriSchemeHttp || page.Scheme == Uri.UriSchemeHttps)
        && string.Equals(page.Authority, request.Host.ToUriComponent(), StringComparison.OrdinalIgnoreCase)
            ? page.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped)
            : null;

    /// <summary>Keeps the first message for each field, which is what Inertia expects, and as many fields as fit.</summary>
    private static Dictionary<string, string> Shorten(IReadOnlyDictionary<string, string[]> errors)
    {
        var kept = new Dictionary<string, string>();
        var size = 2;
        foreach (var (path, messages) in errors)
        {
            // Inertia writes items[0].count as items.0.count.
            var field = Brackets().Replace(path, ".$1").TrimStart('.');
            size += JsonSerializer.SerializeToUtf8Bytes(field).Length + JsonSerializer.SerializeToUtf8Bytes(messages[0]).Length + 2;
            if (size > MaxBytes)
            {
                break;
            }

            kept.TryAdd(field, messages[0]);
        }

        // The page must be told about at least one error, or it takes the form to have been accepted.
        if (kept.Count == 0)
        {
            kept[""] = "The form is not valid.";
        }

        return kept;
    }

    private static CookieOptions CreateOptions(HttpRequest request) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        MaxAge = TimeSpan.FromMinutes(5),
        Path = request.PathBase.HasValue ? request.PathBase.ToUriComponent() : "/",
        SameSite = SameSiteMode.Lax,
        Secure = request.IsHttps,
    };

    [GeneratedRegex(@"\[([^\]]*)\]")]
    private static partial Regex Brackets();
}
