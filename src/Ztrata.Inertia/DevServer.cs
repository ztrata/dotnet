using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ztrata.Inertia;

/// <summary>
/// Prepares the frontend in development. With <c>dotnet watch</c> it starts Vite's dev server, and otherwise it builds the
/// frontend before the app starts. The plugin in <c>vite.bridge.ts</c> writes the dev server's address to a file, since
/// Vite takes another port if its own is in use. It also tells open pages to load their props again when the app's code changes.
/// </summary>
internal sealed class DevServer(
    IOptions<InertiaOptions> options, IWebHostEnvironment environment, IServer server, ILogger<DevServer> logger)
    : IHostedLifecycleService, IDisposable
{
    private const string DefaultUrl = "http://localhost:5173";
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim _lock = new(1);
    private Process? _process;
    private HttpClient? _client;
    private bool _usesBuiltFiles;

    private ViteOptions Options => options.Value.Vite;

    public bool IsUsed => environment.IsDevelopment() && Options.DevServer is not null && !_usesBuiltFiles;

    private bool IsAutomatic => IsUsed && Options.DevServer == ViteOptions.Auto;

    /// <summary>
    /// Nothing loads the scripts of the in-memory servers that tests and build-time OpenAPI documents use, so those don't need Vite.
    /// </summary>
    private bool IsVisited => server.GetType().Name is not ("TestServer" or "NoopServer");

    private static bool IsWatched => Environment.GetEnvironmentVariable("DOTNET_WATCH") == "1";

    private string Root => environment.ContentRootPath;

    private string StateFolder => Path.Combine(Root, "node_modules", ".ztrata");

    private string PidFile => Path.Combine(StateFolder, "app.pid");

    public async Task<string> GetUrlAsync(CancellationToken cancellationToken)
    {
        if (!IsAutomatic)
        {
            return Options.DevServer!.TrimEnd('/');
        }

        if (!IsVisited)
        {
            return DefaultUrl;
        }

        if (await FindAsync(cancellationToken) is { } running)
        {
            return running;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_process is null or { HasExited: true } && await FindAsync(cancellationToken) is null)
            {
                Start();
            }

            var started = Stopwatch.GetTimestamp();
            while (true)
            {
                // Read before looking for the address, which could otherwise appear in between.
                var hasExited = _process is { HasExited: true };
                if (await FindAsync(cancellationToken) is { } url)
                {
                    return url;
                }

                if (hasExited)
                {
                    throw new InvalidOperationException(
                        $"'{Options.DevCommand}' stopped with exit code {_process!.ExitCode}. The terminal shows why. Reload this page to try again.");
                }

                if (Stopwatch.GetElapsedTime(started) > StartTimeout)
                {
                    throw new InvalidOperationException(
                        $"'{Options.DevCommand}' is running, but Vite's address is unknown. Add the plugin from 'vite.bridge.ts' "
                        + "in a new app to your Vite configuration, or set 'inertia.Vite.DevServer' to the address.");
                }

                await Task.Delay(100, cancellationToken);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Builds the frontend before the web server starts, which is always the last service to do so.</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // A dev server that was started by hand is up to date, and refreshes pages too. One from 'dotnet watch' could stop any moment.
        if (!IsAutomatic || !IsVisited || IsWatched || await FindAsync(cancellationToken, onlyIndependent: true) is not null)
        {
            return;
        }

        _usesBuiltFiles = true;
        if (Options.BuildCommand is not { } command || !HasPackageFile)
        {
            return;
        }

        CheckPackages();
        using var build = Run(command);
        try
        {
            await build.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            build.Kill(entireProcessTree: true);
            throw;
        }

        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"The frontend could not be built: '{command}' stopped with exit code {build.ExitCode}. Its output above shows why.");
        }

        // A first build can create this folder, which is only looked for when the app is set up.
        var webRoot = Path.Combine(Root, "wwwroot");
        if (environment.WebRootFileProvider is NullFileProvider && Directory.Exists(webRoot))
        {
            environment.WebRootPath = webRoot;
            environment.WebRootFileProvider = new PhysicalFileProvider(webRoot);
        }
    }

    /// <summary>Starts Vite with the app, so that it is ready by the first visit.</summary>
    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        if (!IsUsed || !IsVisited || !IsWatched)
        {
            return;
        }

        if (Options.HotDataReload)
        {
            _client = CreateClient();
            HotReload.Applied += ReloadPages;

            // Pages can still be open from before 'dotnet watch' restarted the app.
            ReloadPages();
        }

        if (IsAutomatic)
        {
            await StartViteAsync(cancellationToken);
        }
    }

    private async Task StartViteAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (await FindAsync(cancellationToken) is null)
            {
                if (Options.DevCommand is not null)
                {
                    Start();
                }
            }
            else if (!IsRunning(ReadPid()))
            {
                // Left running by the previous app, which 'dotnet watch' has restarted.
                WritePid();
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            // The app still works without its frontend, and pages explain the problem as well.
            logger.LogWarning("{Message}", exception.Message);
        }
        finally
        {
            _lock.Release();
        }
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Vite keeps running while the app restarts, and stops by itself if the app doesn't come back.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }

    /// <summary>An app can also be disposed without being stopped.</summary>
    public void Dispose() => HotReload.Applied -= ReloadPages;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Doesn't wait for Vite, since that would hold up hot reload or the start of the app.</summary>
    private void ReloadPages() => _ = ReloadPagesAsync();

    private async Task ReloadPagesAsync()
    {
        try
        {
            var url = IsAutomatic ? await FindAsync(CancellationToken.None) : Options.DevServer!.TrimEnd('/');
            if (url is not null)
            {
                var address = $"{url}/@ztrata/reload";
                using var response = await _client!.PostAsync(address, content: null);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Open pages could not be told to load their props again: '{Address}' responded with {StatusCode}. Update "
                        + "'vite.bridge.ts' to the one from a new app. If 'inertia.Vite.DevServer' is set, it must include Vite's 'base'.",
                        address, (int)response.StatusCode);
                }
            }
        }
        catch (Exception exception)
        {
            // Without Vite there are no pages to update, and they can always be reloaded by hand.
            logger.LogDebug(exception, "Open pages could not be told to load their props again.");
        }
    }

    /// <summary>Only sends a signal without any data, so it doesn't matter that Vite's certificate is often self-signed.</summary>
    private static HttpClient CreateClient() => new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
    })
    {
        Timeout = TimeSpan.FromSeconds(5),
    };

    private bool HasPackageFile => File.Exists(Path.Combine(Root, "package.json"));

    private void CheckPackages()
    {
        if (!Directory.Exists(Path.Combine(Root, "node_modules")))
        {
            throw new InvalidOperationException($"The frontend's packages are not installed. Run 'npm install' in '{Root}'.");
        }
    }

    private void Start()
    {
        if (!HasPackageFile)
        {
            throw new InvalidOperationException(
                $"There is no 'package.json' in '{Root}', so Vite can't be started. If your frontend is somewhere else, "
                + "start Vite there and set 'inertia.Vite.DevServer' to its address.");
        }

        CheckPackages();
        if (!IsWatched || Options.DevCommand is not { } command)
        {
            throw new InvalidOperationException($"Vite is not running. Run 'npm run dev' in '{Root}'.");
        }

        WritePid();
        _process?.Dispose();
        _process = Run(command);
    }

    /// <summary>Runs a command whose output goes straight to this terminal. It isn't read here, since Vite can outlive the app.</summary>
    private Process Run(string command)
    {
        var start = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", $"/d /s /c \"{command}\"")
            : new ProcessStartInfo("/bin/sh", ["-c", command]);
        start.WorkingDirectory = Root;
        start.RedirectStandardInput = true;
        start.Environment["ZTRATA_STOP_AFTER"] = "30";
        if (OperatingSystem.IsWindows())
        {
            // 'dotnet watch' restarts the app with Ctrl+C, which would otherwise reach Vite too.
            start.CreateNewProcessGroup = true;
        }

        var process = Process.Start(start)!;
        process.StandardInput.Close();
        return process;
    }

    private async Task<string?> FindAsync(CancellationToken cancellationToken, bool onlyIndependent = false)
    {
        State? state;
        try
        {
            state = JsonSerializer.Deserialize<State>(
                await File.ReadAllBytesAsync(Path.Combine(StateFolder, "vite.json"), cancellationToken), Json);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }

        // The file stays behind if Vite was killed.
        if (state is null || (onlyIndependent && state.StopsWithApp) || !IsRunning(state.Pid) || !Uri.TryCreate(state.Url, UriKind.Absolute, out var url))
        {
            return null;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(url.Host, url.Port, timeout.Token);
            return state.Url.TrimEnd('/');
        }
        catch (Exception exception) when (
            exception is SocketException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private void WritePid()
    {
        Directory.CreateDirectory(StateFolder);
        File.WriteAllText(PidFile, Environment.ProcessId.ToString());
    }

    private int ReadPid()
    {
        try
        {
            return int.TryParse(File.ReadAllText(PidFile), out var pid) ? pid : 0;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    private static bool IsRunning(int pid)
    {
        if (pid <= 0)
        {
            return false;
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // It exists, but belongs to someone else.
            return true;
        }
    }

    private sealed record State(string Url, int Pid, bool StopsWithApp);
}
