using Microsoft.AspNetCore.Http;

namespace Ztrata.Inertia;

/// <summary>Leaves the app for another URL. Create one with <see cref="Inertia.Location"/>.</summary>
public sealed class InertiaLocationResult : IResult
{
    internal InertiaLocationResult(string url) => Url = url;

    public string Url { get; }

    public Task ExecuteAsync(HttpContext context)
    {
        if (!context.Request.IsInertia())
        {
            return TypedResults.Redirect(Url).ExecuteAsync(context);
        }

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        context.Response.Headers[InertiaHeaders.Location] = Url;
        return Task.CompletedTask;
    }
}
