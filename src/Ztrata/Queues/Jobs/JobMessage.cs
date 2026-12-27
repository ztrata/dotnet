using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Ztrata.Queues;

/// <summary>A job as a driver sees it.</summary>
public sealed class JobMessage
{
    private static readonly JsonSerializerOptions Json = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        IncludeFields = true,

        // Otherwise, a value added to a job after it was stored would silently be null or zero.
        RespectRequiredConstructorParameters = true,
    };

    private string? _data;

    /// <summary>Creates a job from what a driver has stored.</summary>
    public JobMessage(string id, string name, string data, IReadOnlyDictionary<string, string> details, int attempt = 1)
        : this(id, name, details, attempt)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
    }

    internal JobMessage(string id, string name, IShouldQueue job, IReadOnlyDictionary<string, string> details, int attempt = 1)
        : this(id, name, details, attempt) => Job = job;

    private JobMessage(string id, string name, IReadOnlyDictionary<string, string> details, int attempt)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(details);
        ArgumentOutOfRangeException.ThrowIfLessThan(attempt, 1);
        Id = id;
        Name = name;
        Details = details;
        Attempt = attempt;
    }

    public string Id { get; }

    /// <summary>The type of job. It is set by <c>[JobName]</c>, or else is the full name of the class.</summary>
    public string Name { get; }

    /// <summary>What packages added to the job when it was dispatched. See <see cref="IJobMiddleware"/>.</summary>
    public IReadOnlyDictionary<string, string> Details { get; }

    /// <summary>Starts at 1, and goes up with each retry.</summary>
    public int Attempt { get; }

    /// <summary>The job as JSON. It is only created when a driver asks for it.</summary>
    /// <exception cref="InvalidOperationException">The job has data that can't be stored.</exception>
    public string Data => _data ??= Write(Job!);

    /// <summary>The job itself, unless it was read from storage.</summary>
    internal IShouldQueue? Job { get; }

    /// <summary>The same job for its next attempt. It is not turned into JSON if it wasn't before.</summary>
    internal JobMessage Next() => Job is null ? new(Id, Name, Data, Details, Attempt + 1) : new(Id, Name, Job, Details, Attempt + 1);

    internal IShouldQueue Read(Type type) =>
        Job ?? (IShouldQueue?)JsonSerializer.Deserialize(Data, type, Json) ?? throw new JsonException("The job is null.");

    private static string Write(IShouldQueue job)
    {
        var type = job.GetType();
        try
        {
            var data = JsonSerializer.Serialize(job, type, Json);

            // Some types can't be read, or lose data without an error, such as a property with a private setter.
            // It is better to find out now than when the job is due to run.
            JobDataCheck.ThrowIfChanged(job, data, type, Json);
            return data;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"'{type}' can't be stored in the queue, because its data can't be written as JSON and read back: {exception.Message}", exception);
        }
    }
}
