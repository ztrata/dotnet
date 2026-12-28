using System.ComponentModel;
using System.Diagnostics;

namespace Ztrata.Cli;

/// <summary>Runs the <c>dotnet</c> command.</summary>
internal static class DotNet
{
    public static async Task<DotNetResult> RunAsync(
        string directory,
        string[] arguments,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }

        using var process = Start(start);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return new(process.ExitCode, await output, await error);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static Process Start(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start)!;
        }
        catch (Win32Exception)
        {
            throw new CliException("Could not run 'dotnet'. Check that the .NET SDK is installed and on your PATH.");
        }
    }
}

/// <summary>Runs <c>dotnet</c> in a folder, as <see cref="DotNet.RunAsync"/> does.</summary>
internal delegate Task<DotNetResult> RunDotNet(
    string directory,
    string[] arguments,
    CancellationToken cancellationToken,
    IReadOnlyDictionary<string, string>? environment = null);

internal sealed record DotNetResult(int ExitCode, string Output, string Error)
{
    public void ThrowIfFailed(string problem)
    {
        if (ExitCode != 0)
        {
            throw new CliException($"{problem}\n{$"{Output}{Error}".Trim()}");
        }
    }
}
