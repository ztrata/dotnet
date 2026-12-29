using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ztrata.Runtime.Tests.Routes.Binding;
using Ztrata.Runtime.Tests.Routes.Validation;

namespace Ztrata.Runtime.Tests.Tracing;

public sealed class RequestTracingTests : IAsyncLifetime
{
    private const string FailedFields = "ztrata.validation.failed_fields";

    private readonly TraceRecorder _traces = new();
    private WebApplication _app = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<Database>().AddScoped<TakenNames>();
        builder.AddZtrata();
        _app = builder.Build();
        _app.UseZtrata();
        await _app.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _traces.Dispose();
    }

    [Theory]
    [InlineData("/binding/7", "Routes/Binding/[Id].cs")]
    [InlineData("/validation/signup", "Routes/Validation/Signup.cs")]
    [InlineData("/health", "Routes/Health/Index.cs")]
    public async Task Request_Has_The_File_That_Handled_It(string url, string file)
    {
        var request = await SendAsync(HttpMethod.Get, url);

        Assert.Equal(file, request.GetTagItem("code.file.path"));
        Assert.Null(request.GetTagItem(FailedFields));
    }

    [Theory]
    [InlineData("""{ "name": "secret-value", "e_mail": "secret" }""", "name,e_mail")]
    [InlineData("""{ "name": "Ada", "address": { "city": "London", "previous": { } } }""", "address.previous.city")]
    [InlineData("""{ "name": "Ada", "items": [{ "count": 8 }, { "count": 9 }] }""", "items[].count")]
    [InlineData("""{ "name": "taken" }""", "name,e_mail,")]

    // The keys of a dictionary come from the request too.
    [InlineData("""{ "name": "Ada", "named": { "secret": { "count": 9 } } }""", "named[]")]
    [InlineData("""{ "name": "Ada", "named": { "secret].x": { "count": 9 } } }""", "named[]")]
    [InlineData("""{ "name": "Ada", "named": { "1].secret": { "count": 9 } } }""", "named[]")]
    [InlineData("""{ "name": "Ada", "named": { "42": { "count": 9 } } }""", "named[]")]

    // So can the names that the app gives to fields.
    [InlineData("""{ "name": "keyed", "named": { "1].secret": { "count": 1 } } }""", "named[]")]

    // Values of the wrong type are found while the JSON is read.
    [InlineData("""{ "name": "Ada", "age": "secret" }""", "age")]
    [InlineData("""{ "name": "Ada", "Age": "secret" }""", "age")]
    [InlineData("""{ "name": "Ada", "named": { "secret": { "count": "x" } } }""", "named")]
    public async Task Refused_Request_Has_The_Fields_That_Failed(string json, string fields)
    {
        var request = await SendAsync(HttpMethod.Post, "/validation/signup", json);

        var failed = Assert.IsType<string[]>(request.GetTagItem(FailedFields));
        Assert.Equal(fields.Split(','), failed);
        Assert.DoesNotContain("secret", TraceRecorder.Dump(request) + string.Join(',', failed));
    }

    /// <summary>Returns what ASP.NET Core recorded of the request.</summary>
    private async Task<Activity> SendAsync(HttpMethod method, string url, string? json = null)
    {
        var trace = ActivityTraceId.CreateRandom();
        var message = new HttpRequestMessage(method, url)
        {
            Headers = { { "traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01" } },
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
        };
        await _app.GetTestClient().SendAsync(message, Token);

        // The response can arrive just before the request has ended.
        while (true)
        {
            if (_traces.InTrace(trace, "") is [var request])
            {
                return request;
            }

            await Task.Delay(5, Token);
        }
    }
}
