using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Tests;

public class ZGeneratorTests
{
    [Fact]
    public void Runs_Without_Errors_On_An_Empty_Compilation()
    {
        var compilation = CSharpCompilation.Create("Tests");

        var result = CSharpGeneratorDriver
            .Create(new ZGenerator())
            .RunGenerators(compilation, TestContext.Current.CancellationToken)
            .GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Null(Assert.Single(result.Results).Exception);
    }
}
