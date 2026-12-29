using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Ztrata.Generator.Tests;

internal static class GeneratorHarness
{
    private const string ProjectDirectory = "C:/App/";

    private const string Usings =
        """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Authorization;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.Extensions.Diagnostics.HealthChecks;
        using Ztrata.DependencyInjection;
        using Ztrata.Health;
        using Ztrata.Queues;

        """;

    private static readonly MetadataReference[] References =
        [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))];

    public static CSharpCompilation Compile(string source) => Compile(("Test.cs", source));

    /// <summary>Compiles files whose paths are relative to the project folder.</summary>
    public static CSharpCompilation Compile(params (string Path, string Source)[] files) => CSharpCompilation.Create(
        "Tests",
        files.Select(file => CSharpSyntaxTree.ParseText(Usings + file.Source, path: ProjectDirectory + file.Path)),
        References,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    public static GeneratorDriver CreateDriver() => CSharpGeneratorDriver.Create(
        [new ZGenerator().AsSourceGenerator()],
        optionsProvider: new ProjectOptions(),
        driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    public static GeneratorDriver Run(string source) => Run(("Test.cs", source));

    /// <summary>Runs the generator, and fails if the code it generated doesn't compile.</summary>
    public static GeneratorDriver Run(params (string Path, string Source)[] files)
    {
        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(Compile(files), out var output, out _, TestContext.Current.CancellationToken);

        Assert.Empty(output.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error));
        return driver;
    }

    /// <summary>Runs the generator twice, and fails if the second run wrote any code again.</summary>
    public static void AssertCached(CSharpCompilation before, CSharpCompilation after)
    {
        var token = TestContext.Current.CancellationToken;
        var result = CreateDriver().RunGenerators(before, token).RunGenerators(after, token).GetRunResult();

        var outputs = Assert.Single(result.Results).TrackedOutputSteps.SelectMany(step => step.Value).SelectMany(step => step.Outputs);
        Assert.All(outputs, output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
    }

    private sealed class ProjectOptions : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options();

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Options : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            {
                value = key == "build_property.ProjectDir" ? ProjectDirectory.Replace('/', '\\') : null;
                return value is not null;
            }
        }
    }
}
