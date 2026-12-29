using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

namespace Ztrata.Telemetry;

public sealed class MetricsOptions
{
    private readonly MeterProviderBuilder _builder;

    internal MetricsOptions(MeterProviderBuilder builder) => _builder = builder;

    /// <summary>
    /// Sends metrics to <c>localhost:4317</c>, or to the address in the <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> environment variable.
    /// Leave it out if the app already has an exporter, as with Aspire's <c>ServiceDefaults</c>.
    /// </summary>
    public MetricsOptions AddOtlpExporter(Action<OtlpExporterOptions>? configure = null)
    {
        _builder.AddOtlpExporter(configure ?? (static _ => { }));
        return this;
    }

    /// <summary>Changes anything else about OpenTelemetry's metrics, such as other exporters, meters or views.</summary>
    public MetricsOptions Configure(Action<MeterProviderBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(_builder);
        return this;
    }
}
