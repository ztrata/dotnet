using Microsoft.AspNetCore.Http;

namespace Ztrata.Inertia;

public sealed class InertiaOptions
{
    internal List<Func<HttpContext, Task<object>>> Shared { get; } = [];

    /// <summary>Where Vite's files come from.</summary>
    public ViteOptions Vite { get; } = new();

    /// <summary>
    /// Changes whenever the frontend does, so that open pages know to reload. By default it is taken from Vite's manifest.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>Writes the HTML document around a page, for the first visit. It must include the view's head and body.</summary>
    public Func<InertiaView, string> Document { get; set; } = static view =>
        $"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        {view.Head}
        </head>
        <body>
        {view.Body}
        </body>
        </html>
        """;

    /// <summary>Adds props to every page. A page's own props replace shared ones with the same name.</summary>
    public void Share(Func<HttpContext, object> props)
    {
        ArgumentNullException.ThrowIfNull(props);
        Shared.Add(context => Task.FromResult(props(context)));
    }

    /// <inheritdoc cref="Share(Func{HttpContext, object})"/>
    public void Share(Func<HttpContext, Task<object>> props)
    {
        ArgumentNullException.ThrowIfNull(props);
        Shared.Add(props);
    }
}

public sealed class ViteOptions
{
    /// <summary>The script that starts the frontend, relative to the folder with Vite's configuration.</summary>
    public string Entry { get; set; } = "Client/app.js";

    /// <summary>The folder in <c>wwwroot</c> that Vite builds to. It must contain a <c>manifest.json</c>.</summary>
    public string BuildPath { get; set; } = "build";

    /// <summary>The address of Vite's dev server, which is used in development. Set it to null to always use built files.</summary>
    public string? DevServer { get; set; } = "http://localhost:5173";

    /// <summary>Turn this on for React, which needs an extra script to refresh components in development.</summary>
    public bool ReactRefresh { get; set; }
}

/// <summary>The parts of the first response that Inertia needs, as HTML.</summary>
/// <param name="Head">The tags that load the frontend.</param>
/// <param name="Body">The element that the page is shown in, and its data.</param>
public sealed record InertiaView(HttpContext Context, string Head, string Body);
