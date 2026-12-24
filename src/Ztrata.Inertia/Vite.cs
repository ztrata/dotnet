using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Ztrata.Inertia;

/// <summary>Finds the frontend's files: on Vite's dev server in development, and otherwise in its manifest.</summary>
internal sealed class Vite(IOptions<InertiaOptions> options, IWebHostEnvironment environment)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private Manifest? _manifest;

    private ViteOptions Options => options.Value.Vite;

    private string? DevServer => environment.IsDevelopment() ? Options.DevServer?.TrimEnd('/') : null;

    private string BuildPath => Options.BuildPath.Trim('/');

    public string GetVersion() => options.Value.Version ?? (DevServer is null ? ReadManifest()?.Version : null) ?? "";

    public string GetTags(HttpContext context)
    {
        if (DevServer is { } server)
        {
            return GetDevTags(server);
        }

        var path = $"{BuildPath}/manifest.json";
        var manifest = ReadManifest() ?? throw new InvalidOperationException(
            $"There is no '{path}' in the web root. Build the frontend with Vite, with 'build.manifest' set to \"manifest.json\".");
        if (!manifest.Chunks.TryGetValue(Options.Entry, out var entry))
        {
            throw new InvalidOperationException(
                $"'{Options.Entry}' is not in '{path}'. Make sure it is in Vite's 'build.rolldownOptions.input'.");
        }

        var chunks = new List<Chunk>();
        Collect(entry);

        var root = $"{context.Request.PathBase.ToUriComponent()}/{BuildPath}/";
        var tags = chunks.SelectMany(static chunk => chunk.Css ?? []).Distinct()
            .Select(file => $"""<link rel="stylesheet" href="{Encode(root + file)}">""")
            .Concat(chunks.Where(chunk => chunk != entry)
                .Select(chunk => $"""<link rel="modulepreload" href="{Encode(root + chunk.File)}">"""))
            .Append($"""<script type="module" src="{Encode(root + entry.File)}"></script>""");
        return string.Join('\n', tags);

        // Imports come first, so that the entry's own styles win.
        void Collect(Chunk chunk, HashSet<string>? visited = null)
        {
            visited ??= [Options.Entry];
            foreach (var import in chunk.Imports ?? [])
            {
                if (visited.Add(import))
                {
                    Collect(manifest.Chunks[import], visited);
                }
            }

            chunks.Add(chunk);
        }
    }

    private string GetDevTags(string server)
    {
        var tags = new StringBuilder();
        if (Options.ReactRefresh)
        {
            tags.Append(
                $"""
                <script type="module">
                import RefreshRuntime from {JsonSerializer.Serialize($"{server}/@react-refresh")};
                RefreshRuntime.injectIntoGlobalHook(window);
                window.$RefreshReg$ = () => {"{}"};
                window.$RefreshSig$ = () => (type) => type;
                window.__vite_plugin_react_preamble_installed__ = true;
                </script>

                """);
        }

        tags.Append($"""<script type="module" src="{Encode($"{server}/@vite/client")}"></script>""").Append('\n');
        tags.Append($"""<script type="module" src="{Encode($"{server}/{Options.Entry}")}"></script>""");
        return tags.ToString();
    }

    /// <summary>Reads the manifest again only if it changed, such as after a new build.</summary>
    private Manifest? ReadManifest()
    {
        var file = environment.WebRootFileProvider.GetFileInfo($"{BuildPath}/manifest.json");
        if (!file.Exists)
        {
            return null;
        }

        if (_manifest is { } known && known.Modified == file.LastModified)
        {
            return known;
        }

        using var stream = file.CreateReadStream();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var bytes = copy.ToArray();
        return _manifest = new Manifest(
            JsonSerializer.Deserialize<Dictionary<string, Chunk>>(bytes, Json)!,
            Convert.ToHexStringLower(SHA256.HashData(bytes))[..16],
            file.LastModified);
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    private sealed record Manifest(Dictionary<string, Chunk> Chunks, string Version, DateTimeOffset Modified);

    private sealed record Chunk(string File, string[]? Css, string[]? Imports);
}
