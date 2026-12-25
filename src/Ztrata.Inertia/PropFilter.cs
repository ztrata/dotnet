using Microsoft.AspNetCore.Http;

namespace Ztrata.Inertia;

/// <summary>Decides which props a request gets.</summary>
internal sealed class PropFilter
{
    private readonly HashSet<string>? _only;
    private readonly HashSet<string> _except = [];

    private PropFilter(bool isPartial, string only, string except)
    {
        IsPartial = isPartial;
        if (!isPartial)
        {
            return;
        }

        if (only.Length > 0)
        {
            // Asking for part of a prop, as in "auth.user", gets all of it.
            _only = [.. Split(only).Select(static path => path.Split('.')[0])];
        }

        // Likewise, a prop is only left out if all of it is unwanted.
        _except = [.. Split(except)];
    }

    /// <summary>Whether the page is already showing, and only wants some props again.</summary>
    public bool IsPartial { get; }

    public static PropFilter Create(HttpRequest request, string component) => new(
        request.IsInertia() && request.Headers[InertiaHeaders.PartialComponent] == component,
        request.Headers[InertiaHeaders.PartialData].ToString(),
        request.Headers[InertiaHeaders.PartialExcept].ToString());

    public bool Includes(string name, PropKind? kind) => kind switch
    {
        PropKind.Always => true,
        PropKind.Optional or PropKind.Deferred => _only?.Contains(name) == true && !_except.Contains(name),
        _ => _only?.Contains(name) != false && !_except.Contains(name),
    };

    private static string[] Split(string names) =>
        names.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
