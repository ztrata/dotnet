using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Ztrata.Telemetry.Tests;

public sealed class UseTracingTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Requests_And_Jobs_Are_Exported_Once()
    {
        var exported = new List<Activity>();

        // Several packages or projects can turn it on, and the app can set up OpenTelemetry itself, as Aspire's ServiceDefaults does.
        await RunAsync(exported, static (options, export) => options.UseTracing().UseTracing(export), static services =>
            services.AddOpenTelemetry().WithTracing(static tracing => tracing.AddAspNetCoreInstrumentation()));

        var request = Assert.Single(exported, static activity => activity.Source.Name == "Microsoft.AspNetCore");
        Assert.Equal("Routes/Index.cs", request.GetTagItem("code.file.path"));
        Assert.Equal(
            ["dispatch Shop.Routes.Greet", "run Shop.Routes.Greet"],
            exported.Where(static activity => activity.Source.Name == "Ztrata").Select(static activity => activity.DisplayName).Order());
    }

    [Fact]
    public async Task Metrics_Can_Be_Exported_Next_To_Traces()
    {
        var exported = new List<Metric>();
        await RunAsync(
            [],
            (options, export) => options.UseTracing(export).UseMetrics(metrics => metrics.Configure(builder => builder.AddInMemoryExporter(exported))),
            static _ => { });

        Assert.Superset(
            new HashSet<string> { "http.server.request.duration", "messaging.client.sent.messages", "messaging.process.duration", "ztrata.job.wait_time" },
            exported.Select(static metric => metric.Name).ToHashSet());
    }

    [Fact]
    public async Task Otlp_Exporter_Can_Be_Added_With_Its_Options()
    {
        var endpoint = new Uri("http://127.0.0.1:1");
        Uri? used = null;
        await RunAsync([], (options, _) => options.UseTracing(tracing => tracing.AddOtlpExporter(otlp =>
        {
            otlp.Endpoint = endpoint;
            otlp.TimeoutMilliseconds = 100;
            used = otlp.Endpoint;
        })), static _ => { });

        Assert.Equal(endpoint, used);
    }

    private static async Task RunAsync(
        List<Activity> exported, Action<ZOptions, Action<TracingOptions>> configure, Action<IServiceCollection> addServices)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        addServices(builder.Services);
        builder.AddZtrata(options => configure(options, tracing => tracing.Configure(builder => builder.AddInMemoryExporter(exported))));

        await using var app = builder.Build();
        app.UseZtrata();
        await app.StartAsync(Token);
        Assert.Equal("ok", await app.GetTestClient().GetStringAsync("/", Token));

        // This lets the request and the job finish.
        await app.StopAsync(Token);
    }
}
