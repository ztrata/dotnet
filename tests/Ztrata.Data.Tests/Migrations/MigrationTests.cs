using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ztrata.Commands;

namespace Ztrata.Data.Tests;

/// <summary>Migrates real database files, through the commands that <c>AddZtrata()</c> registers.</summary>
public sealed class MigrationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ztrata-").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string DatabasePath => Path.Combine(_folder, "test.db");

    public void Dispose()
    {
        using (var connection = new SqliteConnection($"Data Source={DatabasePath}"))
        {
            SqliteConnection.ClearPool(connection);
        }

        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task Migrate_Lists_What_It_Applied()
    {
        await using var app = Build(Use<ShopDb>);

        Assert.Equal(
            "Applied 20260101000000_Initial\nApplied 20260102000000_AddProduct\nApplied 20260103000000_AddAnother\n",
            await RunAsync(app, "migrate"));
        Assert.Equal("There is nothing to migrate.\n", await RunAsync(app, "migrate"));
        Assert.Equal(["First", "Second"], await GetProductsAsync(app));
    }

    [Fact]
    public async Task A_Migration_That_Was_Merged_Late_Does_Not_Undo_Newer_Ones()
    {
        await using var app = Build(Use<ShopDb>);
        await RunAsync(app, "migrate");
        await ExecuteAsync(app, "DELETE FROM __EFMigrationsHistory WHERE MigrationId LIKE '%AddProduct'");

        Assert.Equal("Applied 20260102000000_AddProduct\n", await RunAsync(app, "migrate"));
        Assert.Equal(["First", "Second", "First"], await GetProductsAsync(app));
    }

    [Fact]
    public async Task A_Failed_Migration_Is_Named()
    {
        await using var app = Build(Use<BrokenDb>);

        var (output, error) = await FailAsync(app, "migrate");

        Assert.Equal("Applied 20260101000000_Initial\n", output);
        Assert.StartsWith("Migration '20260102000000_Mistake' failed. ", error);
        Assert.Contains("no such table: Missing", error);
        Assert.DoesNotContain("EnsureCreated", error);
    }

    [Fact]
    public async Task Tables_Made_By_EnsureCreated_Are_Explained()
    {
        await using var app = Build(Use<ShopDb>);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ShopDb>().Database.EnsureCreatedAsync(Token);
        }

        // Also the second time, when the failed attempt has left a table of its own.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var (_, error) = await FailAsync(app, "migrate");

            Assert.Contains("'20260101000000_Initial' failed", error);
            Assert.Contains("made by EnsureCreated()", error);
        }
    }

    [Fact]
    public async Task Models_Without_A_Migration_Are_Reported()
    {
        await using var app = Build(Use<ChangedDb>);

        var (_, error) = await FailAsync(app, "migrate");

        Assert.Contains("The models of 'ChangedDb' have changes without a migration.", error);
        Assert.Contains("Warning: The models have changes without a migration.", await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task Status_Lists_Migrations_Without_Creating_The_Database()
    {
        await using var app = Build(Use<ShopDb>);

        Assert.Equal(
            "Pending  20260101000000_Initial\nPending  20260102000000_AddProduct\nPending  20260103000000_AddAnother\n",
            await RunAsync(app, "migrate:status"));
        Assert.False(File.Exists(DatabasePath));

        await RunAsync(app, "migrate");
        await ExecuteAsync(app, "UPDATE __EFMigrationsHistory SET MigrationId = '20260104000000_Other' WHERE MigrationId LIKE '%AddAnother'");
        Assert.Equal(
            "Applied  20260101000000_Initial\nApplied  20260102000000_AddProduct\nPending  20260103000000_AddAnother\n"
            + "Applied  20260104000000_Other (not in this app)\n",
            await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task Production_Only_Needs_Force_To_Seed()
    {
        await using var app = Build(Use<ShopDb>, Environments.Production);

        var (output, error) = await FailAsync(app, "migrate", "--seed");

        Assert.Equal(("", "The app is running in Production. Use --force to seed its database anyway."), (output, error));
        Assert.False(File.Exists(DatabasePath));
        Assert.Contains("Applied 20260101000000_Initial", await RunAsync(app, "migrate"));
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public async Task Seeders_Run_After_Migrating(string environment, bool isForced)
    {
        var seeding = new FakeSeeding();
        await using var app = Build(Use<ShopDb>, environment, services => services.AddKeyedSingleton<IAppCommand>("db:seed", seeding));

        var output = await RunAsync(app, "migrate", isForced, ["--context", "ShopDb", "--seed"]);

        Assert.EndsWith("Applied 20260103000000_AddAnother\nSeeded\n", output);
        Assert.Equal((0, isForced), (seeding.Context!.Arguments.Count, seeding.Context.IsForced));
    }

    [Fact]
    public async Task Nothing_Is_Migrated_If_There_Are_No_Seeders()
    {
        await using var app = Build(Use<ShopDb>, after: static services =>
        {
            // The generator has registered the seeders of this project.
            foreach (var seeder in services.Where(static service => service.ServiceType.Name == "Seeder").ToArray())
            {
                services.Remove(seeder);
            }
        });

        var (output, error) = await FailAsync(app, "migrate", "--seed");

        Assert.Equal("", output);
        Assert.StartsWith("There are no seeders.", error);
        Assert.False(File.Exists(DatabasePath));
    }

    [Fact]
    public async Task A_Failure_After_Migrating_Is_Not_Blamed_On_A_Migration()
    {
        await using var app = Build(options => options.UseData<ShopDb>(db => db
            .UseSqlite($"Data Source={DatabasePath}")
            .UseAsyncSeeding(static (_, _, _) => throw new InvalidOperationException("Out of seeds"))));

        var (output, error) = await FailAsync(app, "migrate");

        Assert.EndsWith("Applied 20260103000000_AddAnother\n", output);
        Assert.StartsWith("The migrations were applied, but", error);
        Assert.Contains("Out of seeds", error);
        Assert.DoesNotContain("AddAnother", error);
        Assert.DoesNotContain("Pending", await RunAsync(app, "migrate:status"));
    }

    [Theory]
    [InlineData("migrate")]
    [InlineData("migrate:status")]
    public async Task Choosing_A_Context_Leaves_The_Others_Alone(string command)
    {
        await using var app = Build(options => Use<ShopDb>(options)
            .UseData<BrokenDb>(static _ => throw new InvalidOperationException("Not configured"))
            .UseData<UncreatableDb>(static db => db.UseSqlite("Data Source=:memory:")));

        Assert.Contains("Initial", await RunAsync(app, command, false, ["--context", "ShopDb"]));
        var (_, error) = await FailAsync(app, command, "--context", "Missing");
        Assert.Contains("Choose from: BrokenDb, ShopDb, UncreatableDb.", error);
    }

    [Fact]
    public async Task A_Context_Is_Only_Chosen_If_Several_Have_Migrations()
    {
        await using var one = Build(options => Use<TestDb>(Use<ShopDb>(options)));
        Assert.Contains("Pending", await RunAsync(one, "migrate:status"));

        await using var several = Build(options => Use<ShopDb>(Use<BrokenDb>(options)));
        var (_, error) = await FailAsync(several, "migrate");
        Assert.Contains("Choose one with --context: BrokenDb, ShopDb.", error);
        Assert.Contains("AddProduct", await RunAsync(several, "migrate:status", false, ["--context", "Ztrata.Data.Tests.ShopDb"]));
    }

    [Theory]
    [InlineData("There is no DbContext called 'Missing'. Choose from: ShopDb, TestDb.", "--context", "Missing")]
    [InlineData("'TestDb' has no migrations.", "--context", "TestDb")]
    [InlineData("--context needs the class name", "--context")]
    [InlineData("'--sed' is not an option", "--sed")]
    public async Task Wrong_Arguments_Are_Explained(string expected, params string[] arguments)
    {
        await using var app = Build(options => Use<TestDb>(Use<ShopDb>(options)));

        var (_, error) = await FailAsync(app, "migrate", arguments);

        Assert.Contains(expected, error);
        Assert.False(File.Exists(DatabasePath));
    }

    [Fact]
    public async Task An_App_Without_Migrations_Is_Told_How_To_Add_One()
    {
        await using var app = Build(Use<TestDb>);

        var (_, error) = await FailAsync(app, "migrate");

        Assert.Contains("The app has no migrations. Create the first one with 'ztrata make:migration Initial'.", error);
    }

    [Theory]
    [InlineData("Development", true, true)]
    [InlineData("Development", false, false)]
    [InlineData("Production", true, false)]
    [InlineData("Staging", true, false)]
    public async Task Migrating_At_Startup_Is_Opt_In_And_Only_For_Development(string environment, bool isOn, bool isMigrated)
    {
        var probe = new StartProbe(DatabasePath);
        await using var app = Build(
            options =>
            {
                // Added first, but still has to start after the database is migrated.
                options.Services.AddSingleton<IHostedService>(probe);
                Use<ShopDb>(options);
                if (isOn)
                {
                    options.MigrateAtStartup();
                }
            },
            environment);

        await app.StartAsync(Token);
        await app.StopAsync(Token);

        Assert.Equal(isMigrated, probe.HadDatabase);
        if (isMigrated)
        {
            Assert.Equal(["First", "Second"], await GetProductsAsync(app));
        }
    }

    [Fact]
    public async Task A_Failure_At_Startup_Stops_The_App()
    {
        await using var app = Build(options => Use<BrokenDb>(options).MigrateAtStartup());

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => app.StartAsync(Token));

        Assert.Contains("'20260102000000_Mistake' failed", exception.Message);
    }

    [Fact]
    public async Task Rollback_Undoes_The_Latest_Migration()
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");

        Assert.Equal("Undid 20260103000000_AddAnother\n", await RunAsync(app, "migrate:rollback"));
        Assert.Equal(
            "Applied  20260101000000_Initial\nApplied  20260102000000_AddProduct\nPending  20260103000000_AddAnother\n",
            await RunAsync(app, "migrate:status"));
        Assert.Equal("Undid 20260102000000_AddProduct\n", await RunAsync(app, "migrate:rollback"));
        Assert.Equal(
            "Applied 20260102000000_AddProduct\nApplied 20260103000000_AddAnother\n", await RunAsync(app, "migrate"));
    }

    [Theory]
    [InlineData("2", "Undid 20260103000000_AddAnother\nUndid 20260102000000_AddProduct\n")]
    [InlineData("3", "Undid 20260103000000_AddAnother\nUndid 20260102000000_AddProduct\nUndid 20260101000000_Initial\n")]
    [InlineData("99", "Undid 20260103000000_AddAnother\nUndid 20260102000000_AddProduct\nUndid 20260101000000_Initial\n")]
    public async Task Rollback_Undoes_Several_Steps(string step, string expected)
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");

        Assert.Equal(expected, await RunAsync(app, "migrate:rollback", false, ["--context", "UndoDb", "--step", step]));
    }

    [Fact]
    public async Task Rollback_Does_Not_Create_A_Database()
    {
        await using var app = Build(Use<UndoDb>);

        Assert.Equal("There is nothing to undo.\n", await RunAsync(app, "migrate:rollback"));
        Assert.False(File.Exists(DatabasePath));
    }

    [Theory]
    [InlineData("--step", "0")]
    [InlineData("--step", "-1")]
    [InlineData("--step", "two")]
    [InlineData("--step")]
    public async Task Rollback_Needs_A_Step_Of_At_Least_One(params string[] arguments)
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");

        var (output, error) = await FailAsync(app, "migrate:rollback", arguments);

        Assert.Equal(("", "--step needs a whole number that is 1 or more."), (output, error));
        Assert.DoesNotContain("Pending", await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task A_Migration_That_Can_Not_Be_Undone_Is_Named()
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");
        await ExecuteAsync<UndoDb>(app, "CREATE TABLE Stuck (Id INTEGER)");

        var (output, error) = await FailAsync(app, "migrate:rollback", "--step", "3");

        Assert.Equal("Undid 20260103000000_AddAnother\n", output);
        Assert.StartsWith("Migration '20260102000000_AddProduct' could not be undone. ", error);
        Assert.Contains("Stuck", error);
    }

    [Fact]
    public async Task Rollback_Never_Applies_An_Older_Migration()
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");
        await ExecuteAsync<UndoDb>(app, "DELETE FROM __EFMigrationsHistory WHERE MigrationId LIKE '%Initial'");
        var status = await RunAsync(app, "migrate:status");

        var (output, error) = await FailAsync(app, "migrate:rollback");

        Assert.Equal("", output);
        Assert.Contains("would also apply '20260101000000_Initial'", error);
        Assert.Equal(status, await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task Rollback_Does_Not_Skip_A_Migration_From_Elsewhere()
    {
        await using var app = Build(Use<UndoDb>);
        await RunAsync(app, "migrate");
        await ExecuteAsync<UndoDb>(app, "INSERT INTO __EFMigrationsHistory VALUES ('20260104000000_Other', '10.0.0')");
        var status = await RunAsync(app, "migrate:status");

        var (output, error) = await FailAsync(app, "migrate:rollback", "--step", "2");

        Assert.Equal("", output);
        Assert.StartsWith("Migration '20260104000000_Other' can't be undone, as it is not in this app.", error);
        Assert.Equal(status, await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task Rollback_Only_Warns_If_Seeding_Fails_Afterwards()
    {
        await using var app = Build(options => options.UseData<UndoDb>(db => db
            .UseSqlite($"Data Source={DatabasePath}")
            .UseAsyncSeeding(static async (db, _, token) => await db.Set<Product>().AnyAsync(token))));
        await RunAsync(app, "migrate");

        var output = await RunAsync(app, "migrate:rollback", false, ["--step", "3"]);

        Assert.Contains("Undid 20260101000000_Initial\nWarning: The migrations were undone, but", output);
        Assert.DoesNotContain("Applied", await RunAsync(app, "migrate:status"));
    }

    [Fact]
    public async Task Fresh_Drops_The_Database_And_Migrates()
    {
        await using var app = Build(Use<ShopDb>);
        const string applied =
            "Applied 20260101000000_Initial\nApplied 20260102000000_AddProduct\nApplied 20260103000000_AddAnother\n";

        Assert.Equal($"Database '{DatabasePath}' doesn't exist yet.\n{applied}", await RunAsync(app, "migrate:fresh"));
        await ExecuteAsync(app, "INSERT INTO Products (Name) VALUES ('Third')");
        Assert.Equal($"Dropped database '{DatabasePath}'\n{applied}", await RunAsync(app, "migrate:fresh"));
        Assert.Equal(["First", "Second"], await GetProductsAsync(app));
    }

    [Fact]
    public async Task Fresh_Can_Seed()
    {
        var seeding = new FakeSeeding();
        await using var app = Build(Use<ShopDb>, before: services => services.AddKeyedSingleton<IAppCommand>("db:seed", seeding));

        Assert.EndsWith(
            "Applied 20260103000000_AddAnother\nSeeded\n",
            await RunAsync(app, "migrate:fresh", false, ["--context", "ShopDb", "--seed"]));
        Assert.Empty(seeding.Context!.Arguments);
    }

    [Fact]
    public async Task Fresh_Keeps_The_Database_If_It_Could_Not_Finish()
    {
        await File.WriteAllTextAsync(DatabasePath, "", Token);

        await using var changed = Build(Use<ChangedDb>);
        var (_, error) = await FailAsync(changed, "migrate:fresh");
        Assert.Contains("The models of 'ChangedDb' have changes without a migration.", error);

        await using var unseeded = Build(Use<ShopDb>, after: static services =>
        {
            foreach (var service in services.Where(static service => service.ServiceType.Name == "Seeder").ToArray())
            {
                services.Remove(service);
            }
        });
        (_, error) = await FailAsync(unseeded, "migrate:fresh", "--seed");
        Assert.StartsWith("There are no seeders.", error);

        Assert.True(File.Exists(DatabasePath));
    }

    [Fact]
    public async Task Fresh_Explains_That_It_Is_Not_Allowed_To_Drop_The_Database()
    {
        await using var app = Build(options => options.UseData<ShopDb>(db => db
            .UseSqlite($"Data Source={DatabasePath}")
            .ReplaceService<IRelationalDatabaseCreator, ForbiddenCreator>()));

        var (output, error) = await FailAsync(app, "migrate:fresh");

        Assert.Equal("", output);
        Assert.StartsWith($"Could not drop database '{DatabasePath}'. ", error);
        Assert.Contains("permission denied", error);
        Assert.Contains("isn't allowed to drop databases", error);
    }

    [Theory]
    [InlineData("migrate:rollback", "undo migrations in its database", "Undid 20260103000000_AddAnother")]
    [InlineData("migrate:fresh", "drop its database", "Dropped database")]
    public async Task Production_Needs_Force_To_Delete_Data(string command, string action, string expected)
    {
        await using var app = Build(Use<UndoDb>, Environments.Production);
        await RunAsync(app, "migrate");

        var (output, error) = await FailAsync(app, command);

        Assert.Equal(("", $"The app is running in Production. Use --force to {action} anyway."), (output, error));
        Assert.DoesNotContain("Pending", await RunAsync(app, "migrate:status"));
        Assert.Contains(expected, await RunAsync(app, command, true, []));
    }

    private ZOptions Use<TContext>(ZOptions options)
        where TContext : DbContext => options.UseData<TContext>(db => db.UseSqlite($"Data Source={DatabasePath}"));

    private WebApplication Build(
        Func<ZOptions, ZOptions> configure, string environment = "Development",
        Action<IServiceCollection>? before = null, Action<IServiceCollection>? after = null) =>
        Build(options => { configure(options); }, environment, before, after);

    private static WebApplication Build(Action<ZOptions> configure, string environment,
        Action<IServiceCollection>? before = null, Action<IServiceCollection>? after = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        before?.Invoke(builder.Services);
        builder.AddZtrata(configure);
        after?.Invoke(builder.Services);
        return builder.Build();
    }

    private static Task<string> RunAsync(WebApplication app, string name) => RunAsync(app, name, false, []);

    private static async Task<string> RunAsync(WebApplication app, string name, bool isForced, string[] arguments)
    {
        var (output, exception) = await CaptureAsync(app, name, isForced, arguments);
        Assert.Null(exception);
        return output;
    }

    private static async Task<(string Output, string Error)> FailAsync(WebApplication app, string name, params string[] arguments)
    {
        var (output, exception) = await CaptureAsync(app, name, false, arguments);
        return (output, Assert.IsType<AppCommandException>(exception).Message);
    }

    // No other tests in this project write to the console, and those in one class never run at the same time.
    private static async Task<(string Output, Exception? Exception)> CaptureAsync(
        WebApplication app, string name, bool isForced, string[] arguments)
    {
        var command = app.Services.GetRequiredKeyedService<IAppCommand>(name);
        var context = new AppCommandContext(app.Environment, arguments, isForced);
        var original = Console.Out;
        var output = new StringWriter();
        Console.SetOut(output);
        try
        {
            var exception = await Record.ExceptionAsync(async () => Assert.Equal(0, await command.RunAsync(context, Token)));
            return (output.ToString().ReplaceLineEndings("\n"), exception);
        }
        finally
        {
            Console.SetOut(original);
        }
    }

    private static async Task<string[]> GetProductsAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ShopDb>().Products
            .OrderBy(product => product.Id).Select(product => product.Name).ToArrayAsync(Token);
    }

    private static Task ExecuteAsync(WebApplication app, string sql) => ExecuteAsync<ShopDb>(app, sql);

    private static async Task ExecuteAsync<TContext>(WebApplication app, string sql)
        where TContext : DbContext
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TContext>().Database.ExecuteSqlRawAsync(sql, Token);
    }

    /// <summary>Stands for a server where the user may not drop databases, which SQLite doesn't have.</summary>
    private sealed class ForbiddenCreator(RelationalDatabaseCreatorDependencies dependencies) : RelationalDatabaseCreator(dependencies)
    {
        public override bool Exists() => true;

        public override bool HasTables() => true;

        public override void Create() => throw new NotSupportedException();

        public override void Delete() => throw new SqliteException("permission denied", 3);
    }

    private sealed class FakeSeeding : IAppCommand
    {
        public AppCommandContext? Context { get; private set; }

        public Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken)
        {
            Context = context;
            Console.WriteLine("Seeded");
            return Task.FromResult(0);
        }

        public void Check(AppCommandContext context)
        {
        }
    }

    private sealed class StartProbe(string path) : IHostedService
    {
        public bool HadDatabase { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            HadDatabase = File.Exists(path);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
