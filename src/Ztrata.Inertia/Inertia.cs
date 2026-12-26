namespace Ztrata.Inertia;

/// <summary>Responds with pages that are components in your frontend.</summary>
public static class Inertia
{
    /// <summary>Shows a page.</summary>
    /// <param name="component">The name of the component, as your frontend looks it up, such as <c>users/index</c>.</param>
    /// <param name="props">An object or a dictionary with the component's props.</param>
    public static InertiaResult Render(string component, object? props = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(component);
        return new InertiaResult(component, props);
    }

    /// <summary>Sends the browser to a URL outside the app, or to a page that doesn't use Inertia.</summary>
    public static InertiaLocationResult Location(string url)
    {
        ArgumentException.ThrowIfNullOrEmpty(url);
        return new InertiaLocationResult(url);
    }

    /// <summary>A prop that is left out, and not computed, unless a partial reload asks for it by name.</summary>
    public static InertiaProp Optional<T>(Func<T> get) => new InertiaProp<T>(PropKind.Optional, Wrap(get));

    /// <inheritdoc cref="Optional{T}(Func{T})"/>
    public static InertiaProp Optional<T>(Func<Task<T>> get) => new InertiaProp<T>(PropKind.Optional, get);

    /// <summary>A prop that the page asks for by itself, once it is showing.</summary>
    /// <param name="group">Props in the same group are loaded in one request, and each group in its own.</param>
    public static InertiaProp Defer<T>(Func<T> get, string group = "default") =>
        new InertiaProp<T>(PropKind.Deferred, Wrap(get), group);

    /// <inheritdoc cref="Defer{T}(Func{T}, string)"/>
    public static InertiaProp Defer<T>(Func<Task<T>> get, string group = "default") =>
        new InertiaProp<T>(PropKind.Deferred, get, group);

    /// <summary>A prop that is part of every response, even of partial reloads that don't ask for it.</summary>
    public static InertiaProp Always<T>(T value) => new InertiaProp<T>(PropKind.Always, () => Task.FromResult(value));

    private static Func<Task<T>> Wrap<T>(Func<T> get) => () => Task.FromResult(get());
}
