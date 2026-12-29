namespace Ztrata.Generator.Tests;

public class HealthTests
{
    private const string Check = " : IHealthCheck { public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken token) => null!; }";

    [Fact]
    public Task Registers_Health_Checks_And_Maps_Health_Routes() => Verify(GeneratorHarness.Run(
        ("Checks.cs", $"""
        namespace App;

        [HealthCheck("payments")]
        public class PaymentsCheck{Check}

        [HealthCheck("disk", FailureStatus = HealthStatus.Degraded, Tags = ["slow"])]
        internal class DiskCheck{Check}
        """),
        ("Routes/Health/Index.cs", """
        namespace App.Routes;

        [HealthChecks(Except = ["disk"])]
        public static class Health;
        """),
        ("Routes/Health/Disk.cs", """
        namespace App.Routes;

        [Authorize("Admin")]
        [HealthChecks("disk", "payments")]
        public static class DiskHealth;
        """),
        ("Routes/Index.cs", "[HealthChecks] public static class Everything;")));

    [Theory]
    [InlineData("Routes/A.cs", "[HealthChecks] public static class A { public static void Get() { } }", "ZTR108", "methods that handle requests")]
    [InlineData("Routes/A.cs", "[HealthChecks(\"a\", Except = [\"b\"])] public static class A;", "ZTR108", "keep only one")]
    [InlineData("Routes/A.cs", "[HealthChecks(\" \")] public static class A;", "ZTR108", "is empty")]
    [InlineData("Routes/A.cs", "[HealthChecks(null!)] public static class A;", "ZTR108", "is null")]
    [InlineData("Routes/A.cs", "[HealthChecks] file static class A;", "ZTR108", "not accessible")]
    [InlineData("Routes/A.cs", "[HealthChecks] public static class A<T>;", "ZTR108", "generic")]
    [InlineData("Routes/[Id].cs", "[HealthChecks] public static class A;", "ZTR108", "has a parameter")]
    [InlineData("Routes/A.cs", "file class Secret : Attribute; [Secret, HealthChecks] public static class A;", "ZTR108", "[Secret")]
    [InlineData("Routes/A.cs", "[HealthChecks] public class A;", "ZTR101", "[HealthChecks]")]
    [InlineData("Routes/A.cs", "[HealthChecks] public static class A; [HealthChecks] public static class B;", "ZTR102", "'B'")]
    [InlineData("Test.cs", "[HealthCheck(\"a\")] public class A;", "ZTR401", "IHealthCheck")]
    [InlineData("Test.cs", "[HealthChecks(\"a\")] public class A" + Check, "ZTR401", "use [HealthCheck] instead")]
    [InlineData("Test.cs", "[HealthCheck(\"a\")] public abstract class A" + Check, "ZTR401", "abstract")]
    [InlineData("Test.cs", "[HealthCheck(\"\")] public class A" + Check, "ZTR401", "name is empty")]
    [InlineData("Test.cs", "[HealthCheck(\"a\")] public class A" + Check + " [HealthCheck(\"A\")] public class B" + Check, "ZTR401", "'A' is already named 'A'")]
    public void Reports_What_Can_Not_Be_Used(string path, string source, string id, string message)
    {
        var diagnostic = Assert.Single(GeneratorHarness.Run((path, source)).GetRunResult().Diagnostics);

        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
    }

    [Fact]
    public void Reports_A_Health_Route_With_The_Same_Url_As_Another_File()
    {
        var diagnostic = Assert.Single(GeneratorHarness.Run(
            ("Routes/Health.cs", "[HealthChecks] public static class A;"),
            ("Routes/Health/Index.cs", "public static class B { public static void Get() { } public static void Post() { } }")).GetRunResult().Diagnostics);

        Assert.Equal("ZTR107", diagnostic.Id);
        Assert.Contains("GET /health is already handled", diagnostic.GetMessage());
    }

    [Fact]
    public void Moving_Code_Does_Not_Regenerate_Code()
    {
        const string route = "[HealthChecks(\"a\")] public static class A;";
        const string check = "[HealthCheck(\"a\")] public class C" + Check;

        GeneratorHarness.AssertCached(
            GeneratorHarness.Compile(("Routes/A.cs", route), ("C.cs", check)),
            GeneratorHarness.Compile(("Routes/A.cs", "\n// A comment\n" + route), ("C.cs", "\n\n" + check)));
    }
}
