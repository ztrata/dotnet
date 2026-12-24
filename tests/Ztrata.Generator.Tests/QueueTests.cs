using Microsoft.CodeAnalysis.CSharp;

namespace Ztrata.Generator.Tests;

public class QueueTests
{
    [Fact]
    public Task Registers_Jobs_And_Resolves_Their_Services() => Verify(GeneratorHarness.Run(
        """
        namespace App;

        public interface IStore;
        public interface IMailer;

        public record SendEmail(int Id) : IShouldQueue
        {
            public Task HandleAsync(IStore store, IMailer? mailer, CancellationToken token) => Task.CompletedTask;
        }

        public abstract class BaseJob : IShouldQueue
        {
            public ValueTask HandleAsync(IEnumerable<IStore> stores) => default;
        }

        public class Derived : BaseJob;
        internal struct Small : IShouldQueue { internal Task<int> HandleAsync() => Task.FromResult(1); }
        public partial class Split : IShouldQueue;
        public partial class Split : IDisposable
        {
            public Task HandleAsync() => Task.CompletedTask;
            public void Dispose() { }
        }

        public interface ISpecialJob : IShouldQueue;
        """));

    [Theory]
    [InlineData("public class Job<T> : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }", "ZTR201", "generic")]
    [InlineData("file class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }", "ZTR201", "not accessible")]
    [InlineData("public class Outer { private class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; } }", "ZTR201", "not accessible")]
    [InlineData("public class Job : IShouldQueue;", "ZTR202", "no HandleAsync")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; public Task HandleAsync(Uri uri) => Task.CompletedTask; }", "ZTR202", "more than one")]
    [InlineData("public class Job : IShouldQueue { public static Task HandleAsync() => Task.CompletedTask; }", "ZTR202", "static")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync<T>() => Task.CompletedTask; }", "ZTR202", "generic")]
    [InlineData("public class Job : IShouldQueue { Task HandleAsync() => Task.CompletedTask; }", "ZTR202", "not accessible")]
    [InlineData("public class Job : IShouldQueue { public void HandleAsync() { } }", "ZTR202", "does not return a Task")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync(int id) => Task.CompletedTask; }", "ZTR203", "not a service")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync(string name) => Task.CompletedTask; }", "ZTR203", "not a service")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync(in CancellationToken token) => Task.CompletedTask; }", "ZTR203", "by reference")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync([Microsoft.Extensions.DependencyInjection.FromKeyedServices(1)] Uri uri) => Task.CompletedTask; }", "ZTR203", "not supported yet")]
    public void Reports_Jobs_That_Cannot_Be_Run(string source, string id, string message)
    {
        var result = GeneratorHarness.Run(source).GetRunResult();

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
        Assert.EndsWith("Test.cs", diagnostic.Location.GetLineSpan().Path);
        Assert.DoesNotContain("AddJob", Assert.Single(result.GeneratedTrees).ToString());
    }

    [Fact]
    public void Unrelated_Edits_Do_Not_Regenerate_Code()
    {
        var compilation = GeneratorHarness.Compile("public class Job : IShouldQueue { public Task HandleAsync(Uri uri) => Task.CompletedTask; }");
        var unrelated = CSharpSyntaxTree.ParseText("class Unrelated;", cancellationToken: TestContext.Current.CancellationToken);

        GeneratorHarness.AssertCached(compilation, compilation.AddSyntaxTrees(unrelated));
    }
}
