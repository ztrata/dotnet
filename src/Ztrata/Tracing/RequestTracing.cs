using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Ztrata.Tracing;

/// <summary>Adds details to the trace that ASP.NET Core already keeps of each request.</summary>
internal static class RequestTracing
{
    public static void SetFile(HttpContext context, string file) => Find(context)?.SetTag("code.file.path", file);

    /// <summary>Shows that the request was refused because of these fields.</summary>
    /// <param name="paths">Where the fields are in the JSON.</param>
    /// <param name="keyed">The paths whose items may have keys from the request instead of positions.</param>
    public static void SetInvalid(HttpContext context, IEnumerable<string> paths, IReadOnlySet<string> keyed)
    {
        if (Find(context) is { } activity)
        {
            activity.SetTag("ztrata.validation.failed_fields", paths.Select(path => GetField(path, keyed)).Distinct().ToArray());
        }
    }

    private static Activity? Find(HttpContext context) =>
        context.Features.Get<IHttpActivityFeature>()?.Activity is { IsAllDataRequested: true } activity ? activity : null;

    /// <summary>
    /// Leaves out the positions of items, so <c>items[2].count</c> becomes <c>items[].count</c>.
    /// The keys of a dictionary are data from the request, so the path ends at the first one.
    /// A key can look like a position, or have a bracket in it, so the text alone doesn't show where one is.
    /// </summary>
    private static string GetField(string path, IReadOnlySet<string> keyed)
    {
        var field = new StringBuilder(path.Length);
        var rest = path.AsSpan();
        while (rest.IndexOf('[') is >= 0 and var start)
        {
            field.Append(rest[..start]).Append("[]");
            if (keyed.Contains(path[..(path.Length - rest.Length + start)]))
            {
                return field.ToString();
            }

            rest = rest[(start + 1)..];

            var end = rest.IndexOf(']');
            if (end <= 0 || rest[..end].ContainsAnyExceptInRange('0', '9'))
            {
                return field.ToString();
            }

            rest = rest[(end + 1)..];
        }

        return field.Append(rest).ToString();
    }
}
