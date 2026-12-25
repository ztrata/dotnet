namespace Ztrata.Generator.Models;

/// <summary>A database seeder to register.</summary>
/// <param name="Type">The fully qualified seeder type.</param>
/// <param name="Arguments">C# expressions to pass to <c>SeedAsync</c>.</param>
internal sealed record SeederModel(string Type, EquatableArray<string> Arguments, int Order);

/// <summary>Holds either a seeder to register or the reasons it can't be registered.</summary>
internal sealed record SeederResult(SeederModel? Seeder, EquatableArray<DiagnosticModel> Diagnostics);
