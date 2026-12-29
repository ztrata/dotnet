# Ztrata.Telemetry

See what a [Ztrata](https://www.nuget.org/packages/Ztrata) app does in any OpenTelemetry tool, such as the Aspire dashboard: the file that handled each request, the jobs it dispatched, and the pages it rendered.

```sh
dotnet add package Ztrata.Telemetry --prerelease
```

Turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseTracing(tracing => tracing.AddOtlpExporter()));
```

This sends traces to `localhost:4317`, or to the address in the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable.

`options.UseMetrics(metrics => metrics.AddOtlpExporter())` does the same for metrics, which show how long requests take and whether the queue keeps up.

See the full documentation of [tracing](https://github.com/ztrata/dotnet#tracing) and [the queue's metrics](https://github.com/ztrata/dotnet#monitoring-the-queue).
