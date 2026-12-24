using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Tests;

public class ServiceTests
{
    [Fact]
    public Task Registers_Each_Lifetime_As_The_Class_And_Its_Interfaces() => Verify(GeneratorHarness.Run(
        """
        namespace App;

        public interface IClock;
        public interface IReader;
        public interface IWriter;
        public interface IHandler<T>;

        [Singleton] public class Clock : IClock;
        [Scoped] internal class Store : IWriter, IReader, IDisposable { public void Dispose() { } }
        [Transient] public class Handler : IHandler<string>;
        [Scoped] public class Plain;
        public class Outer { [Scoped] internal class Nested; }
        public class NotMarked;
        """));

    [Fact]
    public Task Skips_Interfaces_Generated_Code_Cannot_Use() => Verify(GeneratorHarness.Run(
        """
        namespace App;

        file interface IFileLocal;
        public class Outer
        {
            private interface IPrivate;
            [Scoped] public class Service : IPrivate, IFileLocal;
        }
        """));

    [Theory]
    [InlineData("[Scoped] public static class Service;", "ZTR001", "static")]
    [InlineData("[Scoped] public abstract class Service;", "ZTR001", "abstract")]
    [InlineData("[Scoped] public class Service<T>;", "ZTR001", "generic")]
    [InlineData("[Scoped] file class Service;", "ZTR001", "not accessible")]
    [InlineData("public class Outer { [Scoped] private class Service; }", "ZTR001", "not accessible")]
    [InlineData("[Scoped, Singleton] public class Service;", "ZTR002", "more than one lifetime")]
    public void Reports_Classes_That_Cannot_Be_Registered(string source, string id, string message)
    {
        var result = GeneratorHarness.Run(source).GetRunResult();

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
        Assert.EndsWith("Test.cs", diagnostic.Location.GetLineSpan().Path);
        Assert.DoesNotContain("Service>", Assert.Single(result.GeneratedTrees).ToString());
    }

    [Fact]
    public void Unrelated_Edits_Do_Not_Regenerate_Code()
    {
        var compilation = GeneratorHarness.Compile("[Scoped] public class Service : IDisposable { public void Dispose() { } }");
        var unrelated = CSharpSyntaxTree.ParseText("class Unrelated;", cancellationToken: TestContext.Current.CancellationToken);

        GeneratorHarness.AssertCached(compilation, compilation.AddSyntaxTrees(unrelated));
    }
}
