namespace Ztrata.Health;

/// <summary>
/// Makes a static class in the Routes folder respond with the app's health. The path of the file decides the URL.
/// Runs every health check, unless you say which.
/// </summary>
/// <param name="checks">The names of the health checks to run.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class HealthChecksAttribute(params string[] checks) : Attribute
{
    public string[] Checks { get; } = checks;

    /// <summary>The names of health checks to leave out. Can't be combined with a list of those to run.</summary>
    public string[] Except { get; set; } = [];
}
