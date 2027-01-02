using System.ComponentModel;

namespace Ztrata.Queues;

/// <summary>Dispatches jobs that are stored by the caller instead of the driver. Meant for packages that come with a driver.</summary>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public interface IJobDispatcher
{
    /// <summary>Prepares a job in the same way as <see cref="IQueue"/>, including its middleware, traces and metrics.</summary>
    /// <param name="delay">How long the job should wait. An error if it is negative.</param>
    /// <param name="store">Stores the job where the driver will find it, now or once the caller saves its changes.</param>
    void Dispatch(IShouldQueue job, TimeSpan delay, Action<JobMessage> store);
}
