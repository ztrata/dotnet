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
    [InlineData("[Retry(3)] public class Job : BaseJob;", "retries: 3, delaySeconds: 5);")]
    [InlineData("[Retry(2, delaySeconds: 0)] public class Job : BaseJob;", "retries: 2, delaySeconds: 0);")]
    [InlineData("public class Job : RetriedJob;", "retries: 7, delaySeconds: 5);")]
    [InlineData("[Retry(1)] public class Job : RetriedJob;", "retries: 1, delaySeconds: 5);")]
    public void Retries_Come_From_The_Closest_Attribute(string source, string expected)
    {
        const string bases =
            """
            public abstract class BaseJob : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }
            [Retry(7)] public abstract class RetriedJob : BaseJob;

            """;

        var result = GeneratorHarness.Run(bases + source).GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Contains(expected, Assert.Single(result.GeneratedTrees).ToString());
    }

    [Theory]
    [InlineData("public class Job : BaseJob { static Task FailedAsync() => Task.CompletedTask; }", "ZTR202", "FailedAsync method is static")]
    [InlineData("public class Job : BaseJob { Task FailedAsync() => Task.CompletedTask; }", "ZTR202", "FailedAsync method is not accessible")]
    [InlineData("public class Job : BaseJob { public void FailedAsync() { } }", "ZTR202", "FailedAsync method does not return a Task")]
    [InlineData("public class Job : BaseJob { public Task FailedAsync() => Task.CompletedTask; public Task FailedAsync(Uri uri) => Task.CompletedTask; }", "ZTR202", "more than one FailedAsync")]
    [InlineData("public class Job : BaseJob { public Task FailedAsync(int id) => Task.CompletedTask; }", "ZTR203", "not a service")]
    [InlineData("public class Job : BaseJob { public Task FailedAsync(ArgumentException error) => Task.CompletedTask; }", "ZTR203", "use Exception as its type")]
    [InlineData("public class Job : IShouldQueue { public Task HandleAsync(Exception error) => Task.CompletedTask; }", "ZTR203", "only passed to FailedAsync")]
    [InlineData("[Retry(0)] public class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }", "ZTR204", "at least once")]
    [InlineData("[Retry(1, -1)] public class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }", "ZTR204", "between 0 and 86400")]
    [InlineData("[Retry(1, 86401)] public class Job : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }", "ZTR204", "between 0 and 86400")]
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
        const string baseJob = "public abstract class BaseJob : IShouldQueue { public Task HandleAsync() => Task.CompletedTask; }\n";

        var result = GeneratorHarness.Run(baseJob + source).GetRunResult();

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
        Assert.EndsWith("Test.cs", diagnostic.Location.GetLineSpan().Path);
        Assert.DoesNotContain("AddJob", Assert.Single(result.GeneratedTrees).ToString());
    }

    [Theory]
    [InlineData("public class Job : BaseJob;", "await job.FailedAsync(exception)")]
    [InlineData("public class Job : BaseJob { public new ValueTask FailedAsync(Uri uri, CancellationToken token, Exception? e) => default; }",
        "await job.FailedAsync(services.GetRequiredService<global::System.Uri>(), cancellationToken, exception)")]
    public void FailedAsync_Is_Called_With_The_Exception_And_Services(string source, string expected)
    {
        const string baseJob =
            """
            public abstract class BaseJob : IShouldQueue
            {
                public Task HandleAsync() => Task.CompletedTask;
                public Task FailedAsync(Exception exception) => Task.CompletedTask;
            }

            """;

        var result = GeneratorHarness.Run(baseJob + source).GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Contains(expected, Assert.Single(result.GeneratedTrees).ToString());
    }

    [Fact]
    public void Unrelated_Edits_Do_Not_Regenerate_Code()
    {
        var compilation = GeneratorHarness.Compile("public class Job : IShouldQueue { public Task HandleAsync(Uri uri) => Task.CompletedTask; }");
        var unrelated = CSharpSyntaxTree.ParseText("class Unrelated;", cancellationToken: TestContext.Current.CancellationToken);

        GeneratorHarness.AssertCached(compilation, compilation.AddSyntaxTrees(unrelated));
    }
}
