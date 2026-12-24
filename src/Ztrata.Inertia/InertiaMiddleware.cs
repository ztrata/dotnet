using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Ztrata.Validation;

namespace Ztrata.Inertia;

internal sealed class InertiaMiddleware(RequestDelegate next, Vite vite, ErrorCookie errors)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Features.Set(new InertiaFeature());

        var (request, response) = (context.Request, context.Response);
        if (!request.IsInertia())
        {
            return next(context);
        }

        // The page was loaded with an older frontend, so have the browser load all of it again.
        var version = vite.GetVersion();
        if (HttpMethods.IsGet(request.Method) && request.Headers[InertiaHeaders.Version].ToString() != version)
        {
            response.StatusCode = StatusCodes.Status409Conflict;
            response.Headers[InertiaHeaders.Location] = request.GetEncodedUrl();
            response.Headers[InertiaHeaders.Version] = version;
            return Task.CompletedTask;
        }

        context.Features.Set<IValidationResponder>(errors);
        response.OnStarting(static state =>
        {
            AdjustRedirect((HttpContext)state);
            return Task.CompletedTask;
        }, context);
        return next(context);
    }

    private static void AdjustRedirect(HttpContext context)
    {
        var (request, response) = (context.Request, context.Response);

        // After a 302, browsers would repeat a PUT, PATCH or DELETE at the new URL.
        if (response.StatusCode == StatusCodes.Status302Found && !HttpMethods.IsGet(request.Method))
        {
            response.StatusCode = StatusCodes.Status303SeeOther;
        }

        // Scripts can't see the fragment of a redirect they follow, so Inertia has to make the visit itself.
        if (response.StatusCode is StatusCodes.Status302Found or StatusCodes.Status303SeeOther
            && response.Headers.Location.ToString() is var location
            && location.Contains('#')
            && !request.IsPrefetch()
            && Uri.TryCreate(new Uri(request.GetEncodedUrl()), location, out var url))
        {
            response.StatusCode = StatusCodes.Status409Conflict;
            response.Headers.Remove("Location");
            response.Headers[InertiaHeaders.Redirect] = url.AbsoluteUri;
        }
    }
}

/// <summary>Shows that the middleware is in use, as pages don't work without it.</summary>
internal sealed class InertiaFeature;
