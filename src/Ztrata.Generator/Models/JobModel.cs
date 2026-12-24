namespace Ztrata.Generator.Models;

/// <summary>A job to register.</summary>
/// <param name="Type">The fully qualified job type.</param>
/// <param name="Arguments">C# expressions to pass to <c>HandleAsync</c>.</param>
internal sealed record JobModel(string Type, EquatableArray<string> Arguments);

/// <summary>Holds either a job to register or the reasons it can't be registered.</summary>
internal sealed record JobResult(JobModel? Job, EquatableArray<DiagnosticModel> Diagnostics);
