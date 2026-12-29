using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using Ztrata;
using Ztrata.Telemetry;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class MetricsExtensions
{
    /// <summary>
    /// Measures requests and jobs with OpenTelemetry. Nothing is sent anywhere until you add an exporter,
    /// such as with <c>metrics.AddOtlpExporter()</c>, unless the app already has one.
    /// </summary>
    public static ZOptions UseMetrics(this ZOptions options, Action<MetricsOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Services.AddOpenTelemetry().WithMetrics(metrics =>
        {
            metrics.AddAspNetCoreInstrumentation().AddMeter("Ztrata*");
            configure?.Invoke(new MetricsOptions(metrics));
        });
        return options;
    }
}
