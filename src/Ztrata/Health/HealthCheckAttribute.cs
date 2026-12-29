using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Ztrata.Health;

/// <summary>
/// Adds a class that implements <see cref="IHealthCheck"/> to the app's health checks. Its constructor can take services.
/// To give it a URL, add a file with <see cref="HealthChecksAttribute"/> to the Routes folder.
/// </summary>
/// <param name="name">What the health check is called. Each one needs a name of its own.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class HealthCheckAttribute(string name) : Attribute
{
    public string Name { get; } = name;

    /// <summary>What to report if the check throws. The check can also report this itself, as <c>context.Registration.FailureStatus</c>.</summary>
    public HealthStatus FailureStatus { get; set; } = HealthStatus.Unhealthy;

    /// <summary>Groups health checks for other code that chooses which ones to run.</summary>
    public string[] Tags { get; set; } = [];
}
