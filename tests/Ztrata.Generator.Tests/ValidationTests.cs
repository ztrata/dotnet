namespace Ztrata.Generator.Tests;

public class ValidationTests
{
    private const string Usings =
        """
        using System.ComponentModel.DataAnnotations;
        using Ztrata.Validation;

        """;

    [Fact]
    public Task Checks_Rules_On_Every_Type_In_The_Body() => Verify(GeneratorHarness.Run(("Routes/Orders.cs", Usings +
        """
        namespace App;

        public record Order([Required] string Name, List<Line> Lines, Plain Plain) : IShouldValidate
        {
            public Task ValidateAsync(ValidationErrors errors, IStock stock, CancellationToken token) => Task.CompletedTask;
        }

        public record Line([Range(1, 10, ErrorMessage = "Too \"many\"")] int Count);
        public record Plain(string Text);
        public interface IStock;

        public static class Orders
        {
            public static void Get([Range(1, 100)] int page = 1) { }
            public static void Post(Order order) { }
        }
        """)));

    [Fact]
    public void Types_Without_Rules_Generate_No_Validators()
    {
        var result = GeneratorHarness.Run(("Routes/A.cs",
            "public record Order(string Name, List<Order> Parts); public static class A { public static void Post(Order order) { } }")).GetRunResult();

        Assert.DoesNotContain(result.GeneratedTrees, tree => tree.FilePath.Contains("Validators"));
    }

    [Theory]
    [InlineData("public class Body : IShouldValidate;", "Body body", "has no ValidateAsync method")]
    [InlineData("public class Body : IShouldValidate { public Task ValidateAsync(CancellationToken token) => null!; }", "Body body", "no ValidationErrors parameter")]
    [InlineData("public class Body : IShouldValidate { public Task ValidateAsync(ValidationErrors errors, int count) => null!; }", "Body body", "'count' parameter")]
    [InlineData("public class Body : IShouldValidate { public void ValidateAsync(ValidationErrors errors) { } }", "Body body", "does not return a Task")]
    [InlineData("public class Outer { private class Odd : ValidationAttribute; public class Body { [Odd] public int Count { get; set; } } }", "Outer.Body body", "[Odd]")]
    [InlineData("", "[Required] CancellationToken body", "does not come from the request")]
    public void Reports_Rules_That_Cannot_Be_Checked(string types, string parameter, string message)
    {
        var source = $"{Usings}{types} public static class A {{ public static void Post({parameter}) {{ }} }}";

        var diagnostic = Assert.Single(GeneratorHarness.Run(("Routes/A.cs", source)).GetRunResult().Diagnostics);

        Assert.Equal("ZTR105", diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
    }

    [Fact]
    public void Reports_Rules_On_Models_Loaded_By_Their_Key()
    {
        const string source =
            "public class User : Ztrata.Data.Model<User>; public static class A { public static void Get([Required] User user) { } }";

        var diagnostic = Assert.Single(GeneratorHarness.Run(("Routes/[User].cs", Usings + source)).GetRunResult().Diagnostics);

        Assert.Contains("loaded by its key", diagnostic.GetMessage());
    }
}
