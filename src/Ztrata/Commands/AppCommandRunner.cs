using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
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

    private static bool IsRequested => !string.IsNullOrEmpty(RequestedName);

    public static void AddIfRequested(WebApplicationBuilder builder)
    {
        if (!IsRequested)
        {
            return;
        }

        Replace(builder.Services);

        // Runs when the app is built, so that it also replaces lifetimes added after AddZtrata(), as UseConsoleLifetime() does.
        // Other containers have copied the services by then, which is why ThrowIfReplaced is needed too.
        builder.Host.ConfigureContainer<object>(static (_, container) =>
        {
            if (container is IServiceCollection services)
            {
                Replace(services);
            }
        });

        static void Replace(IServiceCollection services) =>
            services.Replace(ServiceDescriptor.Singleton<IHostLifetime, AppCommandRunner>());
    }

    /// <summary>Stops the app before anything starts if another lifetime has taken over, as the command would never run.</summary>
    public static void ThrowIfReplaced(IServiceProvider services)
    {
        if (IsRequested && services.GetService<IHostLifetime>() is not AppCommandRunner and var lifetime)
        {
            throw new InvalidOperationException(
                $"The app can't run '{RequestedName}', as '{lifetime?.GetType()}' has replaced the host lifetime that Ztrata uses for commands. "
                + "Call AddZtrata() after the code that sets it.");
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
            var command = services.GetKeyedService<IAppCommand>(name)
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
