using Microsoft.AspNetCore.Http;

namespace Ztrata.Authentication;

/// <summary>
/// What the browser needs to create or use a passkey. Return it from a route, and give the response to
/// <c>PublicKeyCredential.parseCreationOptionsFromJSON</c> or <c>parseRequestOptionsFromJSON</c>.
/// </summary>
public sealed class PasskeyOptions : IResult
{
    internal PasskeyOptions(string json) => Json = json;

    /// <summary>The options as JSON, in the format of the WebAuthn standard.</summary>
    public string Json { get; }

    public Task ExecuteAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Each challenge is for one attempt.
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = "application/json; charset=utf-8";
        return context.Response.WriteAsync(Json, context.RequestAborted);
    }
}
