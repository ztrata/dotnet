namespace Ztrata.Generator.Models;

/// <summary>A class to register. Type names are fully qualified.</summary>
internal sealed record ServiceModel(string Lifetime, string Implementation, EquatableArray<string> Interfaces);

/// <summary>Holds either a service to register or the reason it can't be registered.</summary>
internal sealed record ServiceResult(ServiceModel? Service, DiagnosticModel? Diagnostic);
