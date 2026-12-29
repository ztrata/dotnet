using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Runtime.Tests;

/// <summary>Listens to the metrics of one app, as an OpenTelemetry tool would. Tests that run at the same time have their own.</summary>
public sealed class MetricRecorder : IDisposable
{
    private readonly ConcurrentQueue<Measured> _measured = new();
    private readonly MeterListener _listener = new();

    public MetricRecorder(IServiceProvider services)
    {
        var app = services.GetRequiredService<IMeterFactory>();
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == "Ztrata" && ReferenceEquals(instrument.Meter.Scope, app))
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<int>((instrument, value, tags, _) => Add(instrument, value, tags));
        _listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Add(instrument, value, tags));
        _listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Add(instrument, value, tags));
        _listener.Start();
    }

    /// <summary>What was recorded so far for one type of job.</summary>
    public Measured[] Of(string name, string job) =>
        [.. _measured.Where(item => item.Name == name && Equals(item.Tags["ztrata.job.name"], job))];

    /// <summary>Reads a gauge now. Null if it reports nothing.</summary>
    public double? Read(string name)
    {
        _measured.Clear();
        _listener.RecordObservableInstruments();
        return _measured.SingleOrDefault(item => item.Name == name)?.Value;
    }

    public void Dispose() => _listener.Dispose();

    private void Add(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags) =>
        _measured.Enqueue(new(instrument.Name, value, new(tags.ToArray())));

    public sealed record Measured(string Name, double Value, Dictionary<string, object?> Tags);
}
