using Microsoft.Extensions.Diagnostics.HealthChecks;
using Ztrata.DependencyInjection;
using Ztrata.Health;

namespace Ztrata.Runtime.Tests.Health;

[Scoped]
public class CheckedService
{
    public bool IsWorking => true;
}

/// <summary>Takes a scoped service, which only works if each check has a scope.</summary>
[HealthCheck("working")]
public class WorkingCheck(CheckedService service) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(service.IsWorking ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
}

[HealthCheck("broken", Tags = ["test"])]
public class BrokenCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(HealthCheckResult.Unhealthy("private"));
}
