using Ztrata.Queues;

namespace Ztrata.Runtime.Tests;

/// <summary>What every driver has to do. Inherit from this to test one.</summary>
public abstract class QueueDriverContract
{
    protected static readonly TimeSpan Reservation = TimeSpan.FromMinutes(1);

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    protected abstract IQueueDriver Driver { get; }

    protected static JobMessage CreateJob(string id) =>
        new(id, "job", $$"""{"Text":"{{id}}"}""", new Dictionary<string, string> { ["team"] = id });

    [Fact]
    public async Task Jobs_Are_Claimed_In_Order_With_Everything_They_Had()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        await Driver.EnqueueAsync(CreateJob("b"), Token);

        foreach (var id in new[] { "a", "b" })
        {
            var job = (await ClaimAsync()).Job;
            Assert.Equal((id, "job", $$"""{"Text":"{{id}}"}""", 1), (job.Id, job.Name, job.Data, job.Attempt));
            Assert.Equal([new("team", id)], job.Details);
        }
    }

    [Fact]
    public async Task Claiming_Waits_For_A_Job()
    {
        var claiming = ClaimAsync();
        await Task.Delay(50, Token);
        Assert.False(claiming.IsCompleted);

        await Driver.EnqueueAsync(CreateJob("a"), Token);

        Assert.Equal("a", (await claiming).Job.Id);
    }

    [Fact]
    public async Task Cancelling_A_Claim_Does_Not_Lose_The_Next_Job()
    {
        using var cancellation = new CancellationTokenSource();
        var claiming = Driver.ClaimAsync(Reservation, cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => claiming);

        await Driver.EnqueueAsync(CreateJob("a"), Token);

        Assert.Equal("a", (await ClaimAsync()).Job.Id);
    }

    [Fact]
    public async Task Claimed_Job_Is_Not_Claimed_Again()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        var claim = await ClaimAsync();

        Assert.True(await Driver.ExtendAsync(claim, Reservation, Token));
        await AssertNothingToClaimAsync();
        Assert.True(await Driver.IsPendingAsync("a", Token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Finished_Job_Leaves_The_Queue(bool succeeded)
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        var claim = await ClaimAsync();

        Assert.True(await (succeeded ? Driver.CompleteAsync(claim, Token) : Driver.FailAsync(claim, new InvalidOperationException("Broken"), Token)));

        Assert.False(await Driver.IsPendingAsync("a", Token));
        Assert.False(await Driver.ExtendAsync(claim, Reservation, Token));
        await AssertNothingToClaimAsync();
    }

    [Fact]
    public async Task Retry_Waits_And_Raises_The_Attempt()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        Assert.True(await Driver.RetryAsync(await ClaimAsync(), TimeSpan.FromMilliseconds(500), Token));

        Assert.True(await Driver.IsPendingAsync("a", Token));
        await AssertNothingToClaimAsync();

        var job = (await ClaimAsync()).Job;
        Assert.Equal(("a", 2), (job.Id, job.Attempt));
        Assert.Equal([new("team", "a")], job.Details);
    }

    [Fact]
    public async Task Waiting_Retry_Does_Not_Hold_Up_Other_Jobs()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        await Driver.RetryAsync(await ClaimAsync(), TimeSpan.FromHours(1), Token);
        await Driver.EnqueueAsync(CreateJob("b"), Token);

        Assert.Equal("b", (await ClaimAsync()).Job.Id);
    }

    [Fact]
    public async Task Released_Job_Can_Be_Claimed_With_The_Same_Attempt()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        var first = await ClaimAsync();
        Assert.True(await Driver.ReleaseAsync(first, Token));

        var second = await ClaimAsync();
        Assert.Equal(("a", 1), (second.Job.Id, second.Job.Attempt));

        // The first claim no longer counts.
        Assert.False(await Driver.CompleteAsync(first, Token));
        Assert.False(await Driver.ExtendAsync(first, Reservation, Token));
        Assert.True(await Driver.ExtendAsync(second, Reservation, Token));
    }

    [Fact]
    public async Task Unknown_Job_Is_Not_Pending() => Assert.False(await Driver.IsPendingAsync("missing", Token));

    protected Task<JobClaim> ClaimAsync() => Driver.ClaimAsync(Reservation, Token).WaitAsync(TimeSpan.FromSeconds(10), Token);

    protected async Task AssertNothingToClaimAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Driver.ClaimAsync(Reservation, timeout.Token));
    }
}

/// <summary>What drivers that keep jobs outside the app's memory also have to do.</summary>
public abstract class StoredQueueDriverContract : QueueDriverContract
{
    /// <summary>Creates a driver for the same jobs, as another server would.</summary>
    protected abstract IQueueDriver CreateOther();

    [Fact]
    public async Task Job_And_Its_Attempt_Survive_A_Restart()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        await Driver.RetryAsync(await ClaimAsync(), TimeSpan.Zero, Token);

        var job = (await CreateOther().ClaimAsync(Reservation, Token)).Job;

        Assert.Equal(("a", 2), (job.Id, job.Attempt));
    }

    [Fact]
    public async Task Job_Can_Be_Claimed_Again_When_Its_Reservation_Runs_Out()
    {
        await Driver.EnqueueAsync(CreateJob("a"), Token);
        var first = await Driver.ClaimAsync(TimeSpan.FromMilliseconds(100), Token);

        var second = await CreateOther().ClaimAsync(Reservation, Token);
        Assert.Equal(("a", 1), (second.Job.Id, second.Job.Attempt));

        // Whatever the first server does now must not affect the second.
        Assert.False(await Driver.ExtendAsync(first, Reservation, Token));
        Assert.False(await Driver.CompleteAsync(first, Token));
        Assert.False(await Driver.FailAsync(first, new InvalidOperationException("Broken"), Token));
        Assert.False(await Driver.RetryAsync(first, TimeSpan.Zero, Token));
        Assert.False(await Driver.ReleaseAsync(first, Token));
        await AssertNothingToClaimAsync();
        Assert.True(await Driver.IsPendingAsync("a", Token));
    }

    [Fact]
    public async Task Servers_Do_Not_Claim_The_Same_Job()
    {
        for (var i = 0; i < 50; i++)
        {
            await Driver.EnqueueAsync(CreateJob($"{i}"), Token);
        }

        var claimed = await Task.WhenAll(new[] { Driver, CreateOther() }.Select(driver => Task.Run(async () =>
        {
            var ids = new List<string>();
            for (var i = 0; i < 25; i++)
            {
                ids.Add((await driver.ClaimAsync(Reservation, Token)).Job.Id);
            }

            return ids;
        })));

        Assert.Equal(50, claimed.SelectMany(static ids => ids).Distinct().Count());
    }
}
