using System.Collections.Concurrent;
using System.Data.Common;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Ztrata.Runtime.Tests;

namespace Ztrata.Queues.Database.Tests;

public sealed class SqliteDriverTests(SqliteDatabase database) : DatabaseDriverTests(database), IClassFixture<SqliteDatabase>;

public sealed class PostgresDriverTests(PostgresDatabase database) : DatabaseDriverTests(database), IClassFixture<PostgresDatabase>;

public sealed class SqlServerDriverTests(SqlServerDatabase database) : DatabaseDriverTests(database), IClassFixture<SqlServerDatabase>;

public sealed class LockingSqlServerDriverTests(LockingSqlServerDatabase database)
    : DatabaseDriverTests(database), IClassFixture<LockingSqlServerDatabase>;

/// <summary>What has to work on every database, on top of what every driver has to do.</summary>
public abstract class DatabaseDriverTests(TestDatabase database) : StoredQueueDriverContract, IAsyncLifetime
{
    private readonly List<TestServer> _servers = [];

    protected override IQueueDriver Driver => _servers[0].Driver;

    private TestServer Server => _servers[0];

    public async ValueTask InitializeAsync()
    {
        Assert.SkipWhen(database.SkipReason is not null, database.SkipReason ?? "");
        AddServer();
        await Server.UseDbAsync(static async db =>
            await db.Set<QueuedJob>().ExecuteDeleteAsync(Token)
            + await db.Set<FailedJob>().ExecuteDeleteAsync(Token)
            + await db.Orders.ExecuteDeleteAsync(Token));

        // The first query of each kind is slow, which would upset tests that depend on time.
        await Driver.EnqueueAsync(CreateJob("warm-up"), TimeSpan.Zero, Token);
        await Driver.CompleteAsync(await ClaimAsync(), Token);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var server in _servers)
        {
            await server.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    protected override IQueueDriver CreateOther() => AddServer().Driver;

    [Fact]
    public async Task Added_Job_Is_Queued_When_Changes_Are_Saved()
    {
        var claiming = ClaimAsync();
        await Server.UseDbAsync(async db =>
        {
            db.Orders.Add(new());
            db.AddJob(new WriteEntry("a"));
            Assert.Equal(0, (await Driver.GetBacklogAsync(Token)).Waiting);
            return await db.SaveChangesAsync(Token);
        });

        var job = (await claiming).Job;
        Assert.Equal((typeof(WriteEntry).FullName, """{"Text":"a"}""", 1), (job.Name, job.Data, job.Attempt));
        Assert.Equal(1, await Server.UseDbAsync(static db => db.Orders.CountAsync(Token)));
    }

    [Fact]
    public async Task Job_In_A_Transaction_Is_Queued_Once_It_Is_Committed()
    {
        var claiming = ClaimAsync();
        await Server.UseDbAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(Token);
            db.AddJob(new WriteEntry("a"));
            await db.SaveChangesAsync(Token);
            await Task.Delay(200, Token);
            Assert.False(claiming.IsCompleted);
            await transaction.CommitAsync(Token);
            return 0;
        });

        // The next check is hours away, so the commit has to be what wakes up the worker.
        Assert.Equal("""{"Text":"a"}""", (await claiming).Job.Data);
    }

    [Fact]
    public async Task Job_In_A_Transaction_That_Is_Rolled_Back_Is_Never_Queued()
    {
        await Server.UseDbAsync(static async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(Token);
            db.Orders.Add(new());
            db.AddJob(new WriteEntry("a"));
            await db.SaveChangesAsync(Token);
            await transaction.RollbackAsync(Token);
            return 0;
        });

        await AssertNothingToClaimAsync();
        Assert.Equal(0, await Server.UseDbAsync(static db => db.Set<QueuedJob>().CountAsync(Token)));
        Assert.Equal(0, await Server.UseDbAsync(static db => db.Orders.CountAsync(Token)));
    }

    [Fact]
    public async Task Dispatched_Job_Is_Kept_When_The_Transaction_Around_It_Is_Rolled_Back()
    {
        using (new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        }

        Assert.Equal("a", (await ClaimAsync()).Job.Id);
    }

    [Fact]
    public async Task Job_Is_Not_Claimed_With_A_Reservation_That_Ran_Out_While_Waiting_For_A_Lock()
    {
        var reservation = TimeSpan.FromSeconds(1);
        var server = AddServer(interceptor: new FirstClaimInterceptor { Before = () => Task.Delay(reservation * 1.5, Token) });
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);

        var claim = await server.Driver.ClaimAsync(reservation, Token);
        var now = DateTime.UtcNow;

        Assert.Equal("a", claim.Job.Id);
        Assert.True(await Server.UseDbAsync(db => db.Set<QueuedJob>().AnyAsync(job => job.AvailableAt > now, Token)));
    }

    [Fact]
    public async Task Job_That_Another_Server_Took_Over_During_The_Claim_Is_Left_To_It()
    {
        JobClaim? taken = null;
        var server = AddServer(interceptor: new FirstClaimInterceptor
        {
            After = async () => taken = await Driver.ClaimAsync(Reservation, Token),
        });
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var claiming = server.Driver.ClaimAsync(TimeSpan.FromMilliseconds(100), timeout.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => claiming);
        Assert.NotNull(taken);
        Assert.True(await Driver.ExtendAsync(taken, Reservation, Token));
    }

    [Fact]
    public async Task Added_Job_Can_Have_A_Delay()
    {
        await Server.UseDbAsync(static db =>
        {
            db.AddJob(new WriteEntry("later"), TimeSpan.FromHours(1));
            db.AddJob(new WriteEntry("never"), TimeSpan.MaxValue);
            db.AddJob(new WriteEntry("now"));
            return db.SaveChangesAsync(Token);
        });

        Assert.Equal("""{"Text":"now"}""", (await ClaimAsync()).Job.Data);
        await AssertNothingToClaimAsync();
    }

    [Fact]
    public async Task Jobs_Saved_Together_Keep_Their_Order()
    {
        await Server.UseDbAsync(static db =>
        {
            for (var i = 0; i < 100; i++)
            {
                db.AddJob(new WriteEntry($"{i}"));
            }

            return db.SaveChangesAsync(Token);
        });

        for (var i = 0; i < 100; i++)
        {
            var claim = await ClaimAsync();
            Assert.Equal($$"""{"Text":"{{i}}"}""", claim.Job.Data);
            await Driver.CompleteAsync(claim, Token);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Failed_Job_Is_Kept_With_Everything_It_Had(bool retry)
    {
        var server = AddServer(retry: retry);
        await server.Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await server.Driver.RetryAsync(await server.Driver.ClaimAsync(Reservation, Token), TimeSpan.Zero, Token);
        var before = DateTime.UtcNow;

        // PostgreSQL can't store either of these characters.
        var exception = new InvalidOperationException("Broken \0 \uD800 é");
        Assert.True(await server.Driver.FailAsync(await server.Driver.ClaimAsync(Reservation, Token), exception, Token));

        var job = Assert.Single(await server.GetFailedAsync());
        Assert.Equal(("a", "job", """{"Text":"a"}""", """{"team":"a"}""", 2), (job.JobId, job.Name, job.Data, job.Details, job.Attempts));
        Assert.Contains("InvalidOperationException: Broken \uFFFD \uFFFD é", job.Exception);
        Assert.InRange(job.FailedAt, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        Assert.Equal(DateTimeKind.Utc, job.FailedAt.Kind);
    }

    [Fact]
    public async Task Job_That_Was_Claimed_Again_Is_Not_Kept_As_Failed()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        var first = await ClaimAsync();
        await Driver.ReleaseAsync(first, Token);
        await ClaimAsync();

        Assert.False(await Driver.FailAsync(first, new InvalidOperationException("Broken"), Token));

        Assert.Empty(await Server.GetFailedAsync());
        Assert.True(await Driver.IsPendingAsync("a", Token));
    }

    [Fact]
    public async Task Jobs_From_Another_Server_Are_Found_By_Checking()
    {
        var other = AddServer(static queue => queue.PollInterval = TimeSpan.FromMilliseconds(100));
        var claiming = other.Driver.ClaimAsync(Reservation, Token);
        await Task.Delay(50, Token);

        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);

        Assert.Equal("a", (await claiming.WaitAsync(TimeSpan.FromSeconds(10), Token)).Job.Id);
    }

    [Fact]
    public async Task Migration_History_Does_Not_Create_The_Tables()
    {
        // Otherwise, they would already exist when the migration that adds them is applied.
        var script = await Server.UseDbAsync(static db => Task.FromResult(db.GetService<IHistoryRepository>().GetCreateScript()));

        Assert.Contains("__EFMigrationsHistory", script);
        Assert.DoesNotContain("Jobs", script);
    }

    [Fact]
    public async Task Busy_Servers_Run_Each_Job_Once()
    {
        const int Jobs = 120;
        var runs = new ConcurrentBag<string>();
        var left = Jobs;
        using var done = CancellationTokenSource.CreateLinkedTokenSource(Token);
        done.CancelAfter(TimeSpan.FromSeconds(60));

        var servers = Enumerable.Range(0, 4).Select(_ => AddServer(static queue => queue.PollInterval = TimeSpan.FromMilliseconds(50))).ToArray();
        var dispatching = Enumerable.Range(0, 4).Select(server => Task.Run(async () =>
        {
            for (var i = server; i < Jobs; i += 4)
            {
                await servers[server].Driver.EnqueueAsync(CreateJob($"{i}"), TimeSpan.Zero, done.Token);
            }
        }));
        var running = servers.Select(server => Task.Run(async () =>
        {
            while (Volatile.Read(ref left) > 0)
            {
                JobClaim claim;
                try
                {
                    claim = await server.Driver.ClaimAsync(Reservation, done.Token);
                }
                catch (OperationCanceledException) when (Volatile.Read(ref left) <= 0)
                {
                    return;
                }

                runs.Add($"{claim.Job.Id}:{claim.Job.Attempt}");
                Assert.True(await server.Driver.ExtendAsync(claim, Reservation, Token));
                var number = int.Parse(claim.Job.Id);
                if (number % 3 == 0 && claim.Job.Attempt == 1)
                {
                    Assert.True(await server.Driver.RetryAsync(claim, TimeSpan.Zero, Token));
                    continue;
                }

                Assert.True(await (number % 5 == 0
                    ? server.Driver.FailAsync(claim, new InvalidOperationException("Broken"), Token)
                    : server.Driver.CompleteAsync(claim, Token)));
                if (Interlocked.Decrement(ref left) == 0)
                {
                    await done.CancelAsync();
                }
            }
        }));
        await Task.WhenAll([.. dispatching, .. running]);

        var expected = Enumerable.Range(0, Jobs).SelectMany(static i => i % 3 == 0 ? new[] { $"{i}:1", $"{i}:2" } : [$"{i}:1"]);
        Assert.Equal(expected.Order(), runs.Order());
        Assert.Equal(Jobs / 5, (await Server.GetFailedAsync()).Length);
        Assert.Equal(0, await Server.UseDbAsync(static db => db.Set<QueuedJob>().CountAsync(Token)));
    }

    private TestServer AddServer(Action<DatabaseQueueOptions>? configure = null, bool retry = false, IInterceptor? interceptor = null)
    {
        var server = new TestServer(database, configure, retry: retry, interceptor: interceptor);
        _servers.Add(server);
        return server;
    }

    /// <summary>Holds up the first claim of a server, before or after it updates the job.</summary>
    private sealed class FirstClaimInterceptor : DbCommandInterceptor
    {
        private int _before;
        private int _after;

        public Func<Task> Before { get; init; } = static () => Task.CompletedTask;

        public Func<Task> After { get; init; } = static () => Task.CompletedTask;

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.CommandSource == CommandSource.ExecuteUpdate && Interlocked.Exchange(ref _before, 1) == 0)
            {
                await Before();
            }

            return result;
        }

        public override async ValueTask<int> NonQueryExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.CommandSource == CommandSource.ExecuteUpdate && Interlocked.Exchange(ref _after, 1) == 0)
            {
                await After();
            }

            return result;
        }
    }
}
