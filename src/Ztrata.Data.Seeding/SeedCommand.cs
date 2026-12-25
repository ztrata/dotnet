using Microsoft.Extensions.Hosting;

namespace Ztrata.Data.Seeding;

/// <summary>
/// Seeds the database in place of running the app, when <c>ztrata db:seed</c> has started it.
/// This happens after <c>Program.cs</c> has set everything up, but before the server or any other hosted service starts.
/// </summary>
internal sealed class SeedCommand(IServiceProvider services, IHostEnvironment environment) : IHostedLifecycleService
{
    // Set by the CLI, which has its own copy of these names.
    private const string NamesVariable = "ZTRATA_SEED";
    private const string ForceVariable = "ZTRATA_SEED_FORCE";

    /// <summary>What the CLI sends to run every seeder, as an empty variable counts as a missing one.</summary>
    private const string All = "*";

    public static bool IsRequested => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(NamesVariable));

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        var exitCode = await RunAsync(cancellationToken);

        // Writes any log messages that are still waiting. The host itself can't be stopped before it has started.
        if (services is IAsyncDisposable disposable)
        {
            await disposable.DisposeAsync();
        }

        Environment.Exit(exitCode);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        if (environment.IsProduction() && Environment.GetEnvironmentVariable(ForceVariable) != "1")
        {
            await Console.Error.WriteLineAsync("The app is running in Production. Use --force to seed its database anyway.");
            return 1;
        }

        Seeder[] seeders;
        try
        {
            var names = Environment.GetEnvironmentVariable(NamesVariable)!;
            seeders = SeedingExtensions.Find(services, names == All ? [] : names.Split(';'));
        }
        catch (InvalidOperationException exception)
        {
            await Console.Error.WriteLineAsync(exception.Message);
            return 1;
        }

        try
        {
            await SeedingExtensions.RunAsync(
                services, seeders, static seeder => Console.WriteLine($"Seeded {seeder.Type.Name}"), cancellationToken);
            return 0;
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync($"Seeding failed. {exception}");
            return 1;
        }
    }
}
