namespace Ztrata.Queues;

/// <summary>
/// Sets the name a job is stored under, for queues that keep jobs outside the app's memory.
/// By default it is the full name of the class, so renaming or moving the class would strand jobs that are already queued.
/// </summary>
/// <param name="name">Must be unique among the app's jobs. Classes that inherit from the job don't get it.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class JobNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
