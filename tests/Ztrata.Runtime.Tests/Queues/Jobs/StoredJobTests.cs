using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Jobs;

namespace Ztrata.Runtime.Tests;

/// <summary>How jobs are named, written and read.</summary>
public sealed class StoredJobTests : QueueServerTest
{
    [Theory]
    [InlineData("Missing", "{}", "The queue has a job named Missing, which the app doesn't have. It was marked as failed.")]
    [InlineData("renamed", "not JSON", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    [InlineData("renamed", "{}", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    [InlineData("renamed", "null", "Job Ztrata.Runtime.Tests.Jobs.RenamedJob could not be read from the queue. It was marked as failed.")]
    public async Task Job_That_Cannot_Be_Read_Is_Kept_As_Failed_And_The_Next_One_Runs(string name, string data, string message)
    {
        Store.Rows.Add(new() { Id = "1", Name = name, Data = data, Details = [] });
        var server = await StartAsync();
        await new WriteEntry("next").DispatchAsync(server.Queue, Token);

        Assert.Equal("next", await server.NextAsync(Token));
        Assert.Equal(name, Assert.Single(Store.Failed).Name);
        Assert.Equal([message], server.Logs);
    }

    [Fact]
    public async Task Job_Is_Stored_Under_Its_Name()
    {
        var server = await StartAsync();
        await server.App.StopAsync(Token);
        await new RenamedJob("a").DispatchAsync(server.Queue, Token);

        var row = Assert.Single(Store.Rows);
        Assert.Equal(("renamed", """{"Text":"a"}"""), (row.Name, row.Data));
        Assert.Equal("a", await (await StartAsync()).NextAsync(Token));
    }

    [Fact]
    public async Task Jobs_Cannot_Share_A_Name()
    {
        var services = new ServiceCollection();
        JobRegistration.AddJob<RenamedJob>(services, static (_, _, _) => Task.CompletedTask);
        JobRegistration.AddJob<SameName>(services, static (_, _, _) => Task.CompletedTask);
        await using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(provider.GetRequiredService<IQueue>);
        Assert.Contains("both jobs named 'renamed'", error.Message);
    }

    [Fact]
    public async Task Job_That_Cannot_Be_Stored_Fails_When_It_Is_Dispatched()
    {
        var stored = await StartAsync();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new HoldType(typeof(int)).DispatchAsync(stored.Queue, Token));
        Assert.Contains("can't be stored in the queue", error.Message);
        Assert.Empty(Store.Rows);

        // Jobs in memory aren't turned into JSON.
        var memory = await StartAsync(stored: false);
        Assert.Equal(JobOutcome.Succeeded, await TrackAsync(memory, new HoldType(typeof(int))));
    }

    [Fact]
    public async Task Job_That_Would_Lose_A_Value_Fails_When_It_Is_Dispatched()
    {
        var server = await StartAsync();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => HoldPrivateValue.Create(42).DispatchAsync(server.Queue, Token));

        Assert.Contains("'Value' is different after it is read back", error.Message);
        Assert.DoesNotContain("42", error.Message);
        Assert.Empty(Store.Rows);
    }

    public static TheoryData<HoldAny, string> LostTypes => new()
    {
        { new(Value: "secret"), "'Value' holds a 'System.String', but would be read back as a 'System.Text.Json.JsonElement'" },
        { new(Shape: new Circle("red")), "'Shape' holds a" },
        { new(Shapes: [new("red"), new Circle("red")]), "'Shapes[]' holds a" },
        { new(Values: new() { ["secret"] = 1 }), "'Values[]' holds a" },
    };

    [Theory]
    [MemberData(nameof(LostTypes), DisableDiscoveryEnumeration = true)]
    public async Task Job_That_Would_Lose_A_Type_Fails_When_It_Is_Dispatched(HoldAny job, string message)
    {
        var server = await StartAsync();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => job.DispatchAsync(server.Queue, Token));

        Assert.Contains(message, error.Message);
        Assert.DoesNotContain("secret", error.Message);
        Assert.Empty(Store.Rows);
    }

    [Fact]
    public async Task Stored_Job_Can_Hold_Types_That_Are_Kept()
    {
        var server = await StartAsync();
        await new HoldKeptTypes(
            "text",
            new Dog(),
            new[] { new Shape("red") },
            new ConcurrentDictionary<string, Shape> { ["a"] = new("green"), ["b"] = new("blue") },
            new JsonObject { ["x"] = 1 },
            (1, "one")).DispatchAsync(server.Queue, Token);

        Assert.Equal("String Dog red blue 1 (1, one)", await server.NextAsync(Token));
    }

    [Fact]
    public async Task Stored_Job_Keeps_All_Its_Values()
    {
        var server = await StartAsync();
        var at = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2));
        await new HoldValues(1, ["x", "y"]) { Name = "Ada", At = at, Prices = { ["a"] = 5m } }.DispatchAsync(server.Queue, Token);

        Assert.Equal($"1 x,y Ada {at:O} 5 2", await server.NextAsync(Token));
    }

    /// <summary>Abstract, so that the generator doesn't register it for every test.</summary>
    [JobName("renamed")]
    private abstract record SameName : IShouldQueue;
}
