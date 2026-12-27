using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Ztrata.Commands;

/// <summary>
/// Runs a command in place of the app, when the <c>ztrata</c> tool has asked for one.
/// The host waits for its lifetime before it creates any hosted service, so none of them can start first,
/// whatever order they were added in.
/// </summary>
internal sealed class AppCommandRunner(IServiceProvider services, IHostEnvironment environment) : IHostLifetime
{
    // Set by the CLI, which has its own copy of these names. It also looks for this class in the app's Ztrata.dll.
    private const string NameVariable = "ZTRATA_COMMAND";
    private const string ArgumentsVariable = "ZTRATA_COMMAND_ARGUMENTS";
    private const string ForceVariable = "ZTRATA_COMMAND_FORCE";

    private static string? RequestedName => Environment.GetEnvironmentVariable(NameVariable);

    public static void AddIfRequested(IServiceCollection services)
    {
        if (!string.IsNullOrEmpty(RequestedName))
        {
            services.Replace(ServiceDescriptor.Singleton<IHostLifetime, AppCommandRunner>());
        }
    }

    // The host's token is left out, since HostOptions.StartupTimeout would cancel commands that take long.
    public async Task WaitForStartAsync(CancellationToken cancellationToken)
    {
        var exitCode = await RunAsync();

        // Writes any log messages that are still waiting. The host itself can't be stopped before it has started.
        if (services is IAsyncDisposable disposable)
        {
            await disposable.DisposeAsync();
        }

        Environment.Exit(exitCode);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<int> RunAsync()
    {
        using var stop = new CancellationTokenSource();
        void Stop(PosixSignalContext signal)
        {
            signal.Cancel = true;
            stop.Cancel();
        }

        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

        var name = RequestedName!;
        try
        {
            var command = services.GetServices<IAppCommand>().FirstOrDefault(command => command.Name == name)
                ?? throw new AppCommandException($"The app can't run '{name}', as it doesn't use the package that handles it.");
            var arguments = Environment.GetEnvironmentVariable(ArgumentsVariable) is { Length: > 0 } json
                ? JsonSerializer.Deserialize<string[]>(json) ?? []
                : [];
            var isForced = Environment.GetEnvironmentVariable(ForceVariable) == "1";
            return await command.RunAsync(new(environment, arguments, isForced), stop.Token);
        }
        catch (AppCommandException exception)
        {
            await Console.Error.WriteLineAsync(exception.Message);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            await Console.Error.WriteLineAsync($"'{name}' was stopped.");
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync($"'{name}' failed. {exception}");
        }

        return 1;
    }
}
