using OpenTelemetry.Exporter;
using OpenTelemetry.Trace;

namespace Ztrata.Telemetry;

public sealed class TracingOptions
{
    private readonly TracerProviderBuilder _builder;

    internal TracingOptions(TracerProviderBuilder builder) => _builder = builder;

    /// <summary>
    /// Sends traces to <c>localhost:4317</c>, or to the address in the <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> environment variable.
    /// Leave it out if the app already has an exporter, as with Aspire's <c>ServiceDefaults</c>.
    /// </summary>
    public TracingOptions AddOtlpExporter(Action<OtlpExporterOptions>? configure = null)
    {
        _builder.AddOtlpExporter(configure ?? (static _ => { }));
        return this;
    }

    /// <summary>Changes anything else about OpenTelemetry's tracing, such as other exporters, sources or sampling.</summary>
    public TracingOptions Configure(Action<TracerProviderBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(_builder);
        return this;
    }
}
