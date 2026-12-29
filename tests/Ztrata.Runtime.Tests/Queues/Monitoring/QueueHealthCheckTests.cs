using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

public sealed class QueueHealthCheckTests : QueueServerTest
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Job_That_Waits_Too_Long_Is_A_Problem(bool stored)
    {
        var server = await StartAsync(stored, configureOptions: AddCheck);
        Assert.Equal(HealthStatus.Healthy, (await CheckAsync(server)).Status);

        await new WaitForGate("busy").DispatchAsync(server.Queue, Token);
        Assert.Equal("busy started", await server.NextAsync(Token));
        await new WriteEntry("a").DispatchAsync(server.Queue, Token);

        await Clock.AdvanceAsync(MaxWait, waits: stored ? 2 : 1, Token);
        Assert.Equal(HealthStatus.Healthy, (await CheckAsync(server)).Status);

        Clock.Advance(TimeSpan.FromSeconds(1));
        var entry = await CheckAsync(server);
        Assert.Equal(HealthStatus.Unhealthy, entry.Status);
        Assert.Equal("The oldest job in the queue has waited for 00:00:11, which is longer than 00:00:10.", entry.Description);

        server.Gates.Open("busy");
        Assert.Equal("busy finished", await server.NextAsync(Token));
        Assert.Equal("a", await server.NextAsync(Token));
        Assert.Equal(HealthStatus.Healthy, (await CheckAsync(server)).Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Worker_That_Has_Stopped_Is_A_Problem(bool stored)
    {
        var server = await StartAsync(stored, configureOptions: static options =>
            options.UseQueue().WithHealthChecks(failureStatus: HealthStatus.Degraded));
        Assert.Equal(HealthStatus.Healthy, (await CheckAsync(server)).Status);

        await server.App.StopAsync(Token);

        var entry = await CheckAsync(server);
        Assert.Equal(HealthStatus.Degraded, entry.Status);
        Assert.Equal("The queue's worker is not running.", entry.Description);
    }

    [Fact]
    public async Task Driver_With_An_Error_Is_A_Problem()
    {
        var server = await StartAsync(
            configureDriver: static driver => driver.ReadingBacklog = static () => throw new IOException("The store is down."),
            configureOptions: AddCheck);

        Assert.Equal(HealthStatus.Unhealthy, (await CheckAsync(server)).Status);
    }

    [Fact]
    public async Task Driver_That_Does_Not_Answer_Is_A_Problem()
    {
        // It ignores its cancellation token too.
        var server = await StartAsync(
            configureDriver: static driver => driver.ReadingBacklog = static () => new TaskCompletionSource().Task,
            configureOptions: AddCheck);

        // One wait checks on tracked jobs, and the other is for the driver.
        var checking = CheckAsync(server);
        await Clock.AdvanceAsync(TimeSpan.FromSeconds(9), waits: 2, Token);
        Assert.False(checking.IsCompleted);

        Clock.Advance(TimeSpan.FromSeconds(1));
        var entry = await checking.WaitAsync(Token);
        Assert.Equal(HealthStatus.Unhealthy, entry.Status);
        Assert.Equal("The queue's driver did not answer within 10 seconds.", entry.Description);
    }

    [Fact]
    public async Task Driver_That_Can_Not_Tell_Is_Not_A_Problem()
    {
        var server = await StartAsync(configureDriver: static driver => driver.ReportsBacklog = false, configureOptions: AddCheck);

        Assert.Equal(HealthStatus.Healthy, (await CheckAsync(server)).Status);
    }

    [Fact]
    public async Task App_Without_Jobs_Is_Healthy()
    {
        // Unlike AddZtrata(), this doesn't register the jobs in this project.
        var builder = WebApplication.CreateBuilder();
        Setup.Add(builder, AddCheck);
        await using var app = builder.Build();

        Assert.Equal(HealthStatus.Healthy, (await app.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Token)).Status);
    }

    [Fact]
    public void Limit_Must_Be_More_Than_Zero() =>
        Assert.Throws<ArgumentOutOfRangeException>("maxWait", () => WebApplication.CreateBuilder().AddZtrata(static options => options.UseQueue().WithHealthChecks(maxWait: TimeSpan.Zero)));

    [Fact]
    public async Task Middleware_Can_Be_Added_After_The_Queue()
    {
        var isUsed = false;
        var builder = WebApplication.CreateBuilder();

        // Unlike UseZtrata(), this leaves out the routes in this project, which need services of their own.
        Setup.Add(builder, options => options.UseQueue().WithHealthChecks().AddMiddleware(_ => isUsed = true));
        await using var app = builder.Build();
        Setup.Use(app);

        Assert.True(isUsed);
    }

    private static void AddCheck(ZOptions options) => options.UseQueue().WithHealthChecks(maxWait: MaxWait);

    private async Task<HealthReportEntry> CheckAsync(Server server) =>
        (await server.App.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Token)).Entries["queue"];
}
