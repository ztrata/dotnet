namespace Ztrata.Queues;

/// <summary>The app's jobs, by type and by the name they are stored under.</summary>
internal sealed class JobCatalog
{
    private readonly Dictionary<Type, JobHandler> _byType = [];
    private readonly Dictionary<string, JobHandler> _byName = new(StringComparer.Ordinal);

    public JobCatalog(IEnumerable<JobHandler> handlers)
    {
        foreach (var handler in handlers)
        {
            if (_byName.TryGetValue(handler.Name, out var other) && other.JobType != handler.JobType)
            {
                throw new InvalidOperationException(
                    $"'{other.JobType}' and '{handler.JobType}' are both jobs named '{handler.Name}'. Give one of them another name with [JobName].");
            }

            _byType[handler.JobType] = handler;
            _byName[handler.Name] = handler;
        }
    }

    public JobHandler? Find(Type type) => _byType.GetValueOrDefault(type);

    public JobHandler? Find(string name) => _byName.GetValueOrDefault(name);
}
