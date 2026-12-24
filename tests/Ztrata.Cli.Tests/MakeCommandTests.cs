namespace Ztrata.Cli.Tests;

public sealed class MakeCommandTests : IDisposable
{
    private readonly CliFixture _cli = new();

    public void Dispose() => _cli.Dispose();

    [Fact]
    public async Task Make_Route_Creates_A_Handler_For_Each_Method()
    {
        var (exitCode, output, error) = await _cli.RunAsync("make:route", "Users/[Id]", "--methods", "delete,get");

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Equal("Created Routes/Users/[Id].cs (GET, DELETE /users/{id})", output.Trim());
        Assert.Equal(
            """
            namespace my_app.Routes.Users;

            public static class UsersById
            {
                public static IResult Get(int id) => TypedResults.Ok();

                public static IResult Delete(int id) => TypedResults.NoContent();
            }

            """.ReplaceLineEndings("\n"),
            _cli.Read("Routes/Users/[Id].cs"));
    }

    [Theory]
    [InlineData("Index", "Routes/Index.cs", "my_app.Routes;", "class HomeIndex", "Get()", "/)")]
    [InlineData("Users", "Routes/Users.cs", "my_app.Routes;", "class UsersRoute", "Get()", "/users)")]
    [InlineData("blog-posts/[Slug]", "Routes/blog-posts/[Slug].cs", "my_app.Routes.BlogPosts;", "class BlogPostsBySlug", "Get(string slug)", "/blog-posts/{slug})")]
    [InlineData("Users/[UserId]/Posts/Index", "Routes/Users/[UserId]/Posts/Index.cs", "my_app.Routes.Users.ByUserId.Posts;", "class PostsIndex", "Get(int userId)", "/users/{userId}/posts)")]
    [InlineData(@"Routes\Users\[Class].cs", "Routes/Users/[Class].cs", "my_app.Routes.Users;", "class UsersByClass", "Get(string @class)", "/users/{class})")]
    public async Task Make_Route_Follows_The_Path(string path, string file, string @namespace, string type, string method, string url)
    {
        var (exitCode, output, _) = await _cli.RunAsync("make:route", path);

        Assert.Equal(0, exitCode);
        Assert.EndsWith(url, output.Trim());
        var content = _cli.Read(file);
        Assert.Contains($"namespace {@namespace}", content);
        Assert.Contains(type + "\n", content);
        Assert.Contains(method, content);
    }

    [Theory]
    [InlineData("make:route", "../Users")]
    [InlineData("make:route", "Users//Index")]
    [InlineData("make:route", "Users/[1d]")]
    [InlineData("make:route", "[Id]/[id]")]
    [InlineData("make:route", "Users", "--methods", "fetch")]
    [InlineData("make:service", "../Mailer")]
    [InlineData("make:service", "my-service")]
    [InlineData("make:service", "Mailer", "--singleton", "--transient")]
    [InlineData("make:job", "1Job")]
    [InlineData("new", "../app")]
    [InlineData("new", "my app")]
    public async Task Invalid_Input_Creates_Nothing(params string[] arguments)
    {
        var (exitCode, output, error) = await _cli.RunAsync(arguments);

        Assert.Equal((1, ""), (exitCode, output));
        Assert.NotEmpty(error);
        Assert.DoesNotContain("   at ", error);
        Assert.Single(Directory.GetFileSystemEntries(_cli.Folder));
    }

    [Theory]
    [InlineData("Scoped")]
    [InlineData("Singleton", "--singleton")]
    [InlineData("Transient", "--transient")]
    public async Task Make_Service_Marks_The_Lifetime(string lifetime, params string[] options)
    {
        var (exitCode, _, _) = await _cli.RunAsync(["make:service", "Billing/InvoiceSender", .. options]);

        Assert.Equal(0, exitCode);
        Assert.Equal(
            $$"""
            using Ztrata.DependencyInjection;

            namespace my_app.Services.Billing;

            [{{lifetime}}]
            public class InvoiceSender
            {
            }

            """.ReplaceLineEndings("\n"),
            _cli.Read("Services/Billing/InvoiceSender.cs"));
    }

    [Fact]
    public async Task Make_Job_Creates_A_Queueable_Record()
    {
        var (exitCode, _, _) = await _cli.RunAsync("make:job", "SendWelcomeEmail");

        Assert.Equal(0, exitCode);
        var content = _cli.Read("Jobs/SendWelcomeEmail.cs");
        Assert.Contains("namespace my_app.Jobs;", content);
        Assert.Contains("public record SendWelcomeEmail() : IShouldQueue", content);
    }

    [Fact]
    public async Task Existing_Files_Are_Only_Replaced_With_Force()
    {
        var path = Path.Combine(_cli.Folder, "Jobs", "Cleanup.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, "mine", TestContext.Current.CancellationToken);

        var (exitCode, _, error) = await _cli.RunAsync("make:job", "Cleanup");
        Assert.Equal(1, exitCode);
        Assert.Contains("--force", error);
        Assert.Equal("mine", _cli.Read("Jobs/Cleanup.cs"));

        (exitCode, _, _) = await _cli.RunAsync("make:job", "Cleanup", "--force");
        Assert.Equal(0, exitCode);
        Assert.Contains("record Cleanup", _cli.Read("Jobs/Cleanup.cs"));
    }

    [Fact]
    public async Task Files_Go_In_The_Nearest_Project_And_Use_Its_Root_Namespace()
    {
        await File.WriteAllTextAsync(
            Path.Combine(_cli.Folder, "Directory.Build.props"),
            "<Project><PropertyGroup><RootNamespace>Acme.Shop</RootNamespace></PropertyGroup></Project>",
            TestContext.Current.CancellationToken);
        var nested = Directory.CreateDirectory(Path.Combine(_cli.Folder, "Some", "Folder")).FullName;

        var (exitCode, _, _) = await CliFixture.RunInAsync(nested, "make:service", "Mailer");

        Assert.Equal(0, exitCode);
        Assert.Contains("namespace Acme.Shop.Services;", _cli.Read("Services/Mailer.cs"));
    }

    [Fact]
    public async Task More_Than_One_Project_Is_An_Error()
    {
        File.Copy(Path.Combine(_cli.Folder, "my-app.csproj"), Path.Combine(_cli.Folder, "other.csproj"));

        var (exitCode, _, error) = await _cli.RunAsync("make:job", "Cleanup");

        Assert.Equal(1, exitCode);
        Assert.Contains("more than one project", error);
    }

    [Fact]
    public async Task New_Does_Not_Touch_An_Existing_Folder()
    {
        Directory.CreateDirectory(Path.Combine(_cli.Folder, "Shop"));

        var (exitCode, _, error) = await _cli.RunAsync("new", "Shop");

        Assert.Equal(1, exitCode);
        Assert.Contains("already exists", error);
    }
}
