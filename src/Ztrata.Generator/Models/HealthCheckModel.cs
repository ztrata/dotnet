namespace Ztrata.Generator.Models;

/// <summary>A health check to register.</summary>
/// <param name="Type">The fully qualified class.</param>
/// <param name="Attribute">A C# expression that creates its <c>[HealthCheck]</c> attribute.</param>
internal sealed record HealthCheckModel(string Type, string Attribute);

/// <summary>Holds either a health check to register or the reason it can't be registered.</summary>
internal sealed record HealthCheckResult(HealthCheckModel? Check, string Name, LocationModel Location, DiagnosticModel? Diagnostic);
