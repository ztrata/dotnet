using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Queues;

public static class AddJobExtensions
{
    /// <summary>
    /// Adds a job to the context, which is queued when the context's changes are saved. If they are saved in a transaction,
    /// the job only runs once that is committed, and never if it is rolled back.
    /// </summary>
    /// <param name="db">The context that the queue uses.</param>
    /// <param name="delay">How long the job waits, counted from now. An error if it is negative.</param>
    public static void AddJob(this DbContext db, IShouldQueue job, TimeSpan delay = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(job);
        var services = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.ApplicationServiceProvider;
        if (db.Model.FindEntityType(typeof(QueuedJob)) is null || services?.GetService<JobSignal>() is not { } signal)
        {
            throw new InvalidOperationException(
                $"'{db.GetType()}' doesn't store jobs. Call UseQueue().WithDatabase<{db.GetType().Name}>(), and get the context from the app's services.");
        }

        var dispatcher = services.GetService<IJobDispatcher>() ?? throw new InvalidOperationException(
            $"'{job.GetType()}' is not a registered job. Jobs must be declared in the project that calls AddZtrata().");
        dispatcher.Dispatch(job, delay, message => db.Add(QueuedJob.Create(message, signal.GetTimeAfter(delay))));
        signal.Watch(db);
    }
}
