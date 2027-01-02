using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Ztrata.Queues.Database.Tests;

public class Order
{
    public int Id { get; set; }
}

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}

/// <summary>A database for one class of tests, with the tables that the context asks for.</summary>
public abstract class TestDatabase : IAsyncLifetime
{
    /// <summary>Why it can't be used here, or null if it can.</summary>
    public virtual string? SkipReason => null;

    protected string Name { get; } = $"ztrata_{Guid.NewGuid():N}";

    public abstract void Configure(DbContextOptionsBuilder options, bool retry = false);

    protected virtual Task<int> PrepareAsync(DbContext db) => Task.FromResult(0);

    public async ValueTask InitializeAsync()
    {
        if (SkipReason is null)
        {
            await using var server = new TestServer(this);
            await server.UseDbAsync(async db =>
            {
                await db.Database.EnsureCreatedAsync();
                return await PrepareAsync(db);
            });
        }
    }

    public virtual async ValueTask DisposeAsync()
    {
        if (SkipReason is null)
        {
            await using var server = new TestServer(this);
            await server.UseDbAsync(static db => db.Database.EnsureDeletedAsync());
        }

        GC.SuppressFinalize(this);
    }
}

public sealed class SqliteDatabase : TestDatabase
{
    public override void Configure(DbContextOptionsBuilder options, bool retry = false) =>
        options.UseSqlite(new SqliteConnectionStringBuilder { DataSource = Path.Combine(Path.GetTempPath(), $"{Name}.db") }.ToString());
}

/// <summary>Needs a server, whose connection string is in an environment variable. The tests are skipped without one.</summary>
public abstract class ServerDatabase(string variable) : TestDatabase
{
    public override string? SkipReason => ConnectionString is null ? $"{variable} is not set." : null;

    protected string? ConnectionString { get; } = Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value : null;
}

public sealed class PostgresDatabase() : ServerDatabase("ZTRATA_TEST_POSTGRES")
{
    public override void Configure(DbContextOptionsBuilder options, bool retry = false) => options.UseNpgsql(
        new NpgsqlConnectionStringBuilder(ConnectionString) { Database = Name }.ToString(),
        npgsql => _ = retry ? npgsql.EnableRetryOnFailure() : npgsql);
}

public class SqlServerDatabase() : ServerDatabase("ZTRATA_TEST_SQLSERVER")
{
    public override void Configure(DbContextOptionsBuilder options, bool retry = false) => options.UseSqlServer(
        new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = Name }.ToString(),
        sql => _ = retry ? sql.EnableRetryOnFailure() : sql);
}

/// <summary>Reading waits for changes that aren't committed, as in databases that EF Core didn't create. That makes deadlocks more likely.</summary>
public sealed class LockingSqlServerDatabase : SqlServerDatabase
{
#pragma warning disable EF1002 // The name can't be a parameter, and is made up by the test.
    protected override Task<int> PrepareAsync(DbContext db) => db.Database.ExecuteSqlRawAsync(
        $"ALTER DATABASE [{Name}] SET READ_COMMITTED_SNAPSHOT OFF WITH ROLLBACK IMMEDIATE");
#pragma warning restore EF1002
}
