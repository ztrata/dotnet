namespace Ztrata.Generator.Models;

/// <summary>A job to register.</summary>
/// <param name="Type">The fully qualified job type.</param>
/// <param name="Arguments">C# expressions to pass to <c>HandleAsync</c>.</param>
/// <param name="FailedArguments">C# expressions to pass to <c>FailedAsync</c>, or null if the job doesn't have one.</param>
internal sealed record JobModel(string Type, EquatableArray<string> Arguments, RetryModel? Retry, EquatableArray<string>? FailedArguments);

/// <summary>The values of a <c>[Retry]</c> attribute.</summary>
internal sealed record RetryModel(int Times, int DelaySeconds);

/// <summary>Holds either a job to register or the reasons it can't be registered.</summary>
internal sealed record JobResult(JobModel? Job, EquatableArray<DiagnosticModel> Diagnostics);
