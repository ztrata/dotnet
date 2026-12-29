using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace Ztrata.Inertia.Tests;

public sealed class TracingTests : IAsyncLifetime
{
    private readonly ConcurrentQueue<Activity> _finished = new();
    private readonly ActivityListener _listener;
    private bool _isBroken;
    private WebApplication _app = null!;

    public TracingTests()
    {
        _listener = new()
        {
            ShouldListenTo = static source => source.Name is "Ztrata.Inertia" or "Microsoft.AspNetCore",
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _finished.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.AddZtrata(options => options.UseInertia(inertia =>
        {
            inertia.Version = "1";
            inertia.Share(_ => _isBroken ? throw new InvalidOperationException("private") : new { Name = "Zoë" });
        }));
        _app = builder.Build();
        _app.UseZtrata();
        await _app.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _listener.Dispose();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("Items/Index", true)]
    [InlineData("Other", false)]
    public async Task Page_Is_Traced_With_The_Size_Of_Its_Props(string? partial, bool isPartial)
    {
        var (trace, request) = CreateRequest();
        if (partial is not null)
        {
            request.Headers.Add("X-Inertia-Partial-Component", partial);
            request.Headers.Add("X-Inertia-Partial-Data", "text");
        }

        var response = await _app.GetTestClient().SendAsync(request, Token);
        var props = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token)).RootElement.GetProperty("props").GetRawText();

        var render = Assert.Single(Find(trace));
        Assert.Equal("render Items/Index", render.DisplayName);
        Assert.Equal("Items/Index", render.GetTagItem("ztrata.inertia.component"));
        Assert.Equal(isPartial, render.GetTagItem("ztrata.inertia.partial"));
        Assert.Equal((long)Encoding.UTF8.GetByteCount(props), render.GetTagItem("ztrata.inertia.props.size"));
        Assert.Equal(ActivityStatusCode.Unset, render.Status);
    }

    [Fact]
    public async Task Page_That_Fails_Is_An_Error_Without_Its_Message()
    {
        _isBroken = true;
        var (trace, request) = CreateRequest();
        await Assert.ThrowsAsync<InvalidOperationException>(() => _app.GetTestClient().SendAsync(request, Token));

        var render = Assert.Single(Find(trace));
        Assert.Equal(ActivityStatusCode.Error, render.Status);
        Assert.Null(render.StatusDescription);
        Assert.Equal("System.InvalidOperationException", render.GetTagItem("error.type"));
        Assert.Empty(render.Events);
    }

    private static (ActivityTraceId Trace, HttpRequestMessage Request) CreateRequest()
    {
        var trace = ActivityTraceId.CreateRandom();
        return (trace, new(HttpMethod.Get, "/items")
        {
            Headers =
            {
                { "traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01" },
                { "X-Inertia", "true" },
                { "X-Inertia-Version", "1" },
            },
        });
    }

    private IEnumerable<Activity> Find(ActivityTraceId trace)
    {
        // The end of the response is only sent once the page has been traced, but reading it can finish earlier.
        SpinWait.SpinUntil(() => _finished.Any(IsRender), TimeSpan.FromSeconds(10));
        return _finished.Where(IsRender);

        bool IsRender(Activity activity) => activity.TraceId == trace && activity.Source.Name == "Ztrata.Inertia";
    }
}
