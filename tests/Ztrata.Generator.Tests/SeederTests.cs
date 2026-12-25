using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Tests;

public class SeederTests
{
    private const string Prefix = "using Ztrata.Data.Seeding;\n";

    private const string Bases =
        Prefix + "public abstract class BaseSeeder : IDatabaseSeeder { public Task SeedAsync(IServiceProvider services) => Task.CompletedTask; }\n";

    [Theory]
    [InlineData("public class Users : BaseSeeder;",
        "AddSeeder<global::Users>(builder.Services, static async (seeder, services, cancellationToken) => await seeder.SeedAsync(services.GetRequiredService<global::System.IServiceProvider>()));")]
    [InlineData("[SeedOrder(-5)] public class Users : BaseSeeder;", ", order: -5);")]
    [InlineData("internal record Users : IDatabaseSeeder { internal ValueTask SeedAsync(CancellationToken token, Uri? uri) => default; }",
        "await seeder.SeedAsync(cancellationToken, services.GetService<global::System.Uri>()));")]
    public void Registers_Seeders_And_Resolves_Their_Services(string source, string expected)
    {
        var result = GeneratorHarness.Run(Bases + source).GetRunResult();

        Assert.Empty(result.Diagnostics);
        var code = Assert.Single(result.GeneratedTrees).ToString();
        Assert.Contains(expected, code);
        Assert.DoesNotContain("BaseSeeder", code);
    }

    [Theory]
    [InlineData("public class Seeder<T> : BaseSeeder;", "ZTR301", "generic")]
    [InlineData("file class Seeder : BaseSeeder;", "ZTR301", "not accessible")]
    [InlineData("public class Seeder : IDatabaseSeeder;", "ZTR302", "no SeedAsync")]
    [InlineData("public class Seeder : IDatabaseSeeder { public void SeedAsync() { } }", "ZTR302", "does not return a Task")]
    [InlineData("public class Seeder : IDatabaseSeeder { public Task SeedAsync(int count) => Task.CompletedTask; }", "ZTR303", "not a service")]
    public void Reports_Seeders_That_Cannot_Be_Run(string source, string id, string message)
    {
        var result = GeneratorHarness.Run(Bases + source).GetRunResult();

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
        Assert.DoesNotContain("AddSeeder<", Assert.Single(result.GeneratedTrees).ToString());
    }

    [Fact]
    public void Unrelated_Edits_Do_Not_Regenerate_Code()
    {
        var compilation = GeneratorHarness.Compile(Bases + "public class Seeder : BaseSeeder;");
        var unrelated = CSharpSyntaxTree.ParseText("class Unrelated;", cancellationToken: TestContext.Current.CancellationToken);

        GeneratorHarness.AssertCached(compilation, compilation.AddSyntaxTrees(unrelated));
    }
}
