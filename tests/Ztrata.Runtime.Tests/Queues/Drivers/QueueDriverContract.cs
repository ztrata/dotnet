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
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await Driver.EnqueueAsync(CreateJob("b"), TimeSpan.Zero, Token);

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

        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);

        Assert.Equal("a", (await claiming).Job.Id);
    }

    [Fact]
    public async Task Cancelling_A_Claim_Does_Not_Lose_The_Next_Job()
    {
        using var cancellation = new CancellationTokenSource();
        var claiming = Driver.ClaimAsync(Reservation, cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => claiming);

        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);

        Assert.Equal("a", (await ClaimAsync()).Job.Id);
    }

    [Fact]
    public async Task Claimed_Job_Is_Not_Claimed_Again()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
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
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        var claim = await ClaimAsync();

        Assert.True(await (succeeded ? Driver.CompleteAsync(claim, Token) : Driver.FailAsync(claim, new InvalidOperationException("Broken"), Token)));

        Assert.False(await Driver.IsPendingAsync("a", Token));
        Assert.False(await Driver.ExtendAsync(claim, Reservation, Token));
        await AssertNothingToClaimAsync();
    }

    [Fact]
    public async Task Retry_Waits_And_Raises_The_Attempt()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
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
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await Driver.RetryAsync(await ClaimAsync(), TimeSpan.FromHours(1), Token);
        await Driver.EnqueueAsync(CreateJob("b"), TimeSpan.Zero, Token);

        Assert.Equal("b", (await ClaimAsync()).Job.Id);
    }

    [Fact]
    public async Task Delayed_Job_Waits_For_Its_First_Attempt()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.FromMilliseconds(500), Token);

        Assert.True(await Driver.IsPendingAsync("a", Token));
        Assert.Equal(0, (await Driver.GetBacklogAsync(Token)).Waiting);
        await AssertNothingToClaimAsync();

        var job = (await ClaimAsync()).Job;
        Assert.Equal(("a", 1), (job.Id, job.Attempt));
        Assert.Equal([new("team", "a")], job.Details);
    }

    [Fact]
    public async Task Delayed_Job_Does_Not_Hold_Up_Other_Jobs()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.FromHours(1), Token);
        await Driver.EnqueueAsync(CreateJob("b"), TimeSpan.Zero, Token);

        Assert.Equal("b", (await ClaimAsync()).Job.Id);
        await AssertNothingToClaimAsync();
    }

    [Fact]
    public async Task Jobs_Are_Claimed_In_The_Order_They_Became_Due()
    {
        await Driver.EnqueueAsync(CreateJob("second"), TimeSpan.FromMilliseconds(500), Token);
        await Driver.EnqueueAsync(CreateJob("first"), TimeSpan.Zero, Token);
        await Task.Delay(1000, Token);
        await Driver.EnqueueAsync(CreateJob("third"), TimeSpan.Zero, Token);

        foreach (var id in new[] { "first", "second", "third" })
        {
            Assert.Equal(id, (await ClaimAsync()).Job.Id);
        }
    }

    [Fact]
    public async Task Released_Job_Can_Be_Claimed_With_The_Same_Attempt()
    {
        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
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
    public async Task Backlog_Only_Has_Jobs_That_Are_Due_And_Not_Claimed()
    {
        Assert.Equal(new() { Waiting = 0, OldestWait = TimeSpan.Zero }, await Driver.GetBacklogAsync(Token));

        await Driver.EnqueueAsync(CreateJob("a"), TimeSpan.Zero, Token);
        await Driver.EnqueueAsync(CreateJob("b"), TimeSpan.Zero, Token);
        await Task.Delay(50, Token);
        var backlog = await Driver.GetBacklogAsync(Token);
        Assert.Equal(2, backlog.Waiting);
        Assert.InRange(backlog.OldestWait!.Value, TimeSpan.FromMilliseconds(20), TimeSpan.FromMinutes(1));

        // One waits for a retry, and the other is claimed.
        var claim = await ClaimAsync();
        Assert.InRange(claim.Waited!.Value, TimeSpan.FromMilliseconds(20), TimeSpan.FromMinutes(1));
        await Driver.RetryAsync(claim, TimeSpan.FromHours(1), Token);
        var second = await ClaimAsync();
        Assert.Equal(new() { Waiting = 0, OldestWait = TimeSpan.Zero }, await Driver.GetBacklogAsync(Token));

        await Driver.ReleaseAsync(second, Token);
        Assert.Equal(1, (await Driver.GetBacklogAsync(Token)).Waiting);
    }

    [Fact]
    public async Task Unknown_Job_Is_Not_Pending() => Assert.False(await Driver.IsPendingAsync("missing", Token));

    protected Task<JobClaim> ClaimAsync() => Driver.ClaimAsync(Reservation, Token).WaitAsync(TimeSpan.FromSeconds(10), Token);

    protected Task AssertNothingToClaimAsync() => AssertNothingToClaimAsync(Driver);

    protected static async Task AssertNothingToClaimAsync(IQueueDriver driver)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => driver.ClaimAsync(Reservation, timeout.Token));
    }
}
