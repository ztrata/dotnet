using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ztrata.Data.Migrations;

/// <summary>Migrates every context in development, before the server and any other hosted service starts.</summary>
internal sealed partial class StartupMigration(
    IServiceProvider services,
    MigrationContexts contexts,
    IHostEnvironment environment,
    ILogger<StartupMigration> logger) : IHostedLifecycleService
{
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var migrated = contexts.FindWithMigrations(scope.ServiceProvider);
        if (migrated.Length == 0)
        {
            LogNoMigrations();
        }

        foreach (var db in migrated)
        {
            await DatabaseMigrator.MigrateAsync(db, LogApplied, cancellationToken);
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(LogLevel.Information, "Applied migration {Migration}")]
    private partial void LogApplied(string migration);

    [LoggerMessage(LogLevel.Warning, "The app has no migrations to apply. Create the first one with 'dotnet ef migrations add Initial'")]
    private partial void LogNoMigrations();
}
