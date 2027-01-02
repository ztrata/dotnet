using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Ztrata.Queues;

/// <summary>A job in the database that is waiting or running. Use <see cref="IQueue"/> or <c>AddJob</c> to add one.</summary>
[Table("QueuedJobs")]
[Index(nameof(AvailableAt), nameof(Id))]
[Index(nameof(JobId), IsUnique = true)]
public sealed class QueuedJob
{
    private QueuedJob()
    {
    }

    /// <summary>Keeps jobs that are due at the same time in the order they were added.</summary>
    public long Id { get; private set; }

    /// <summary>What traces call the job.</summary>
    [MaxLength(64)]
    public string JobId { get; private set; } = null!;

    /// <summary>The type of job. It is set by <c>[JobName]</c>, or else is the full name of the class.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The job as JSON, which may be private.</summary>
    public string Data { get; private set; } = null!;

    /// <summary>What packages added to the job when it was dispatched, as JSON.</summary>
    public string Details { get; private set; } = null!;

    /// <summary>Starts at 1, and goes up with each retry.</summary>
    public int Attempt { get; private set; }

    /// <summary>When the job is due or, if it is running, when its reservation runs out. In UTC.</summary>
    public DateTime AvailableAt { get; private set; }

    /// <summary>Tells who reserved the job, or null if it is waiting.</summary>
    [MaxLength(64)]
    public string? Token { get; private set; }

    internal static QueuedJob Create(JobMessage job, DateTime availableAt) => new()
    {
        JobId = job.Id,
        Name = job.Name,
        Data = job.Data,
        Details = JsonSerializer.Serialize(job.Details),
        Attempt = job.Attempt,
        AvailableAt = availableAt,
    };

    internal JobMessage ToMessage() =>
        new(JobId, Name, Data, JsonSerializer.Deserialize<Dictionary<string, string>>(Details) ?? [], Attempt);
}
