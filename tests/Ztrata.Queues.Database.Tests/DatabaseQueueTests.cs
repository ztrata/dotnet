using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Queues.Database.Tests;

/// <summary>Whole apps that keep their jobs in a database.</summary>
public sealed class DatabaseQueueTests : IAsyncLifetime
{
    private readonly SqliteDatabase _database = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _database.InitializeAsync();

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Dispatched_Jobs_Run_Without_Waiting_For_The_Next_Check()
    {
        await using var server = new TestServer(_database);
        await server.App.StartAsync(Token);

        await new WriteEntry("queue").DispatchAsync(server.Queue, Token);
        Assert.Equal("queue", await server.Log.NextAsync(Token));

        await server.UseDbAsync(static db =>
        {
            db.AddJob(new WriteEntry("context"));
            return db.SaveChangesAsync(Token);
        });
        Assert.Equal("context", await server.Log.NextAsync(Token));
    }

    [Fact]
    public async Task Server_That_Runs_No_Jobs_Leaves_Them_To_Others()
    {
        await using var web = new TestServer(_database, configureQueue: static queue => queue.RunJobs = false);
        await web.App.StartAsync(Token);
        await new WriteEntry("a").DispatchAsync(web.Queue, Token);
        await Task.Delay(300, Token);
        Assert.Equal(1, (await web.Driver.GetBacklogAsync(Token)).Waiting);

        await using var worker = new TestServer(_database);
        await worker.App.StartAsync(Token);

        Assert.Equal("a", await worker.Log.NextAsync(Token));
        await web.App.StopAsync(Token).WaitAsync(TimeSpan.FromSeconds(5), Token);
    }

    [Fact]
    public async Task Job_That_Fails_For_Good_Is_Kept()
    {
        await using var server = new TestServer(_database);
        await server.App.StartAsync(Token);
        await new FailAlways("me").DispatchAsync(server.Queue, Token);
        Assert.Equal("failed", await server.Log.NextAsync(Token));
        await server.App.StopAsync(Token);

        await using var other = new TestServer(_database);
        var job = Assert.Single(await other.GetFailedAsync());
        Assert.Equal(2, job.Attempts);
        Assert.Contains("Broken by me", job.Exception);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Old_Failed_Jobs_Are_Removed_If_The_App_Asks_For_It(bool remove)
    {
        await using (var server = new TestServer(_database))
        {
            await server.Driver.EnqueueAsync(new("a", "job", "{}", new Dictionary<string, string>()), TimeSpan.Zero, Token);
            await server.Driver.FailAsync(await server.Driver.ClaimAsync(TimeSpan.FromMinutes(1), Token), new InvalidOperationException(), Token);
        }

        await Task.Delay(50, Token);
        await using var later = new TestServer(
            _database, queue => queue.KeepFailedJobsFor = remove ? TimeSpan.FromMilliseconds(10) : TimeSpan.FromDays(1));
        await later.App.StartAsync(Token);

        for (var i = 0; i < 100 && remove && (await later.GetFailedAsync()).Length > 0; i++)
        {
            await Task.Delay(50, Token);
        }

        await Task.Delay(100, Token);
        Assert.Equal(remove ? 0 : 1, (await later.GetFailedAsync()).Length);
    }

    [Fact]
    public async Task Migrations_Create_The_Tables()
    {
        await using var server = new TestServer(_database);

        var operations = await server.UseDbAsync(static db => Task.FromResult(db.GetService<IMigrationsModelDiffer>()
            .GetDifferences(null, db.GetService<IDesignTimeModel>().Model.GetRelationalModel())));

        Assert.Equal(["FailedJobs", "Orders", "QueuedJobs"], operations.OfType<CreateTableOperation>().Select(static table => table.Name).Order());
        Assert.Equal(
            ["IX_FailedJobs_FailedAt", "IX_QueuedJobs_AvailableAt_Id", "IX_QueuedJobs_JobId"],
            operations.OfType<CreateIndexOperation>().Select(static index => index.Name).Order());
    }

    [Fact]
    public async Task App_Can_Rename_The_Tables()
    {
        await using var app = Build(static options => options.UseQueue().WithDatabase<RenamedDb>());
        await using var scope = app.Services.CreateAsyncScope();

        var model = scope.ServiceProvider.GetRequiredService<RenamedDb>().Model;

        Assert.Equal("background_jobs", model.FindEntityType(typeof(QueuedJob))!.GetTableName());
    }

    [Fact]
    public async Task Adding_A_Job_To_Another_Context_Is_An_Error()
    {
        await using var app = Build(static options => options.UseQueue().WithDatabase<ShopDb>());
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RenamedDb>();

        var exception = Assert.Throws<InvalidOperationException>(() => db.AddJob(new WriteEntry("a")));

        Assert.Contains("WithDatabase<RenamedDb>()", exception.Message);
    }

    [Fact]
    public void Queue_Has_Only_One_Database() => Assert.Throws<InvalidOperationException>(() => Build(static options =>
        options.UseQueue().WithDatabase<ShopDb>().WithDatabase<RenamedDb>()));

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, 0)]
    public async Task Settings_Are_Checked_On_Startup(int pollSeconds, int? keepSeconds)
    {
        await using var server = new TestServer(_database, queue =>
        {
            queue.PollInterval = TimeSpan.FromSeconds(pollSeconds);
            queue.KeepFailedJobsFor = keepSeconds is { } seconds ? TimeSpan.FromSeconds(seconds) : null;
        });

        await Assert.ThrowsAsync<OptionsValidationException>(() => server.App.StartAsync(Token));
    }

    private static WebApplication Build(Action<ZOptions> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddZtrata(options =>
        {
            // In this order, the queue is set up before the contexts are.
            configure(options);
            options.UseData<ShopDb>(static db => db.UseSqlite("Data Source=:memory:"));
            options.UseData<RenamedDb>(static db => db.UseSqlite("Data Source=:memory:"));
        });
        return builder.Build();
    }
}

public class RenamedDb(DbContextOptions<RenamedDb> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (modelBuilder.Model.FindEntityType(typeof(QueuedJob)) is not null)
        {
            modelBuilder.Entity<QueuedJob>().ToTable("background_jobs");
        }
    }
}
