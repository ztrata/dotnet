using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;
using Ztrata;
using Ztrata.Telemetry;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class TracingExtensions
{
    /// <summary>
    /// Traces requests, jobs and pages with OpenTelemetry. Nothing is sent anywhere until you add an exporter,
    /// such as with <c>tracing.AddOtlpExporter()</c>, unless the app already has one.
    /// </summary>
    public static ZOptions UseTracing(this ZOptions options, Action<TracingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Services.AddOpenTelemetry().WithTracing(tracing =>
        {
            tracing.AddAspNetCoreInstrumentation().AddSource("Ztrata*");
            configure?.Invoke(new TracingOptions(tracing));
        });
        return options;
    }
}
