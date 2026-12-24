using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Tests;

public class ZtrataGeneratorTests
{
    [Fact]
    public void Runs_without_errors_on_an_empty_compilation()
    {
        var compilation = CSharpCompilation.Create("Tests");

        var result = CSharpGeneratorDriver
            .Create(new ZtrataGenerator())
            .RunGenerators(compilation, TestContext.Current.CancellationToken)
            .GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Null(Assert.Single(result.Results).Exception);
    }
}
