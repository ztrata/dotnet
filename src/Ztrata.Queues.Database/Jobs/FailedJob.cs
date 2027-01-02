using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Ztrata.Queues;

/// <summary>A job that failed and won't be retried. Its data and exception may be private.</summary>
[Table("FailedJobs")]
[Index(nameof(FailedAt))]
public sealed class FailedJob
{
    private FailedJob()
    {
    }

    public long Id { get; private set; }

    /// <summary>What traces call the job.</summary>
    [MaxLength(64)]
    public string JobId { get; private set; } = null!;

    /// <summary>The type of job. It is set by <c>[JobName]</c>, or else is the full name of the class.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The job as JSON.</summary>
    public string Data { get; private set; } = null!;

    /// <summary>What packages added to the job when it was dispatched, as JSON.</summary>
    public string Details { get; private set; } = null!;

    /// <summary>The last exception, with its message and stack trace.</summary>
    public string Exception { get; private set; } = null!;

    /// <summary>How many times the job was tried.</summary>
    public int Attempts { get; private set; }

    /// <summary>In UTC.</summary>
    public DateTime FailedAt { get; private set; }

    internal static FailedJob Create(JobMessage job, Exception exception, DateTime failedAt) => new()
    {
        JobId = job.Id,
        Name = job.Name,
        Data = job.Data,
        Details = JsonSerializer.Serialize(job.Details),
        Exception = Clean(exception.ToString()),
        Attempts = job.Attempt,
        FailedAt = failedAt,
    };

    /// <summary>PostgreSQL refuses null characters and broken Unicode. A job that can't be saved as failed would run again.</summary>
    private static string Clean(string text) => Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text.Replace('\0', '\uFFFD')));
}
