namespace Ztrata.Security;

/// <summary>Settings for the check that refuses requests from other sites.</summary>
public sealed class CsrfOptions
{
    private readonly HashSet<string> _origins = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether to check requests even if the app doesn't sign users in with ASP.NET Core's cookies.</summary>
    internal bool IsRequested { get; set; }

    /// <summary>Lets another site send requests as the user, such as a frontend on its own domain.</summary>
    /// <param name="origin">The scheme, host and any port, such as <c>https://app.example.com</c>.</param>
    public void Trust(string origin)
    {
        ArgumentNullException.ThrowIfNull(origin);
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
            || url.PathAndQuery != "/"
            || url.Fragment.Length > 0
            || url.UserInfo.Length > 0
            || url.Host.Contains('*'))
        {
            throw new ArgumentException(
                $"'{origin}' is not an origin. Use only the scheme, host and any port, such as https://app.example.com.", nameof(origin));
        }

        // Written the way browsers do: without the default port, and with international names encoded.
        var host = url.HostNameType == UriHostNameType.IPv6 ? url.Host : url.IdnHost;
        _origins.Add($"{url.Scheme}://{host}{(url.IsDefaultPort ? "" : $":{url.Port}")}");
    }

    internal bool IsTrusted(string origin) => _origins.Contains(origin);
}
