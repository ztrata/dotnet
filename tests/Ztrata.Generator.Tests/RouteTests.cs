namespace Ztrata.Generator.Tests;

public class RouteTests
{
    [Fact]
    public Task Maps_Files_To_Urls_And_Binds_Parameters() => Verify(GeneratorHarness.Run(
        ("Services.cs",
        """
        namespace App;

        public interface IUsers;
        [Scoped] public class Mailer;
        public enum Sort { Name, Age }
        """),
        ("Routes/Index.cs",
        """
        namespace App.Routes;

        public static class Home
        {
            public static string Get() => "Hi";
        }
        """),
        ("Routes/Users/Index.cs",
        """
        namespace App.Routes.Users;

        public record CreateUser(string Name);

        public static class UsersIndex
        {
            public static Task<List<string>> Get(string? search, IUsers users, Sort sort = Sort.Age, int page = 1) => null!;
            public static async Task Post(CreateUser body, Mailer mailer, IUsers users, CancellationToken token) { }
        }
        """),
        ("Routes/Users/[UserId]/Posts/[Slug].cs",
        """
        namespace App.Routes.Users;

        [Authorize]
        public static class PostBySlug
        {
            [Authorize("Admin", Roles = "Editor")]
            public static ValueTask<IResult> Get(Guid userId, string slug, HttpContext context) => default;
            public static void Delete(int userId, string slug) { }
        }
        """)));

    [Fact]
    public Task Looks_Up_Models_By_The_Key_In_The_Url() => Verify(GeneratorHarness.Run(
        ("Models.cs",
        """
        namespace App;

        public class User : Ztrata.Data.Model<User>;
        public class Post : Ztrata.Data.Model<Post, Guid>;
        public record Edit(string Title);
        """),
        ("Routes/Users/[User]/Posts/[Post].cs",
        """
        namespace App.Routes;

        public static class PostByUser
        {
            public static string Get(User user, Post? post) => "";
            public static void Put(Post post, Edit body, User user) { }
            public static void Delete(User user, [Ztrata.Data.Unscoped] Post post) { }
        }
        """),
        ("Routes/People/[Id].cs",
        """
        namespace App.Routes;

        public static class PersonById
        {
            public static void Get([FromRoute(Name = "id")] User user) { }
        }
        """)));

    [Fact]
    public Task Gets_The_Current_User_Before_Anything_Else() => Verify(GeneratorHarness.Run(
        ("User.cs",
        """
        namespace App;

        public class User : Ztrata.Authentication.Authenticatable<User>;
        """),
        ("Routes/Users/[User].cs",
        """
        namespace App.Routes;

        public static class UserByKey
        {
            public static string Get(User user, [Ztrata.Authentication.CurrentUser] User? me) => "";
            public static void Delete(User user, [Ztrata.Authentication.CurrentUser] User me) { }
        }
        """)));

    [Theory]
    [InlineData("Routes/A.cs", "public record Thing;", "ZTR101", "A.cs")]
    [InlineData("Routes/A.cs", "public static class A { static string Get() => null!; }", "ZTR101", "public static Get")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get() { } } public static class B { public static void Get() { } }", "ZTR102", "'B'")]
    [InlineData("Routes/A b.cs", "public static class A { public static void Get() { } }", "ZTR103", "not allowed")]
    [InlineData("Routes/[Id]/[id].cs", "public static class A { public static void Get(int id) { } }", "ZTR103", "more than once")]
    [InlineData("Routes/[Id].cs", "public static class A { public static void Get() { } }", "ZTR104", "'A.Get' needs a parameter named 'id'")]
    [InlineData("Routes/[Id].cs", "public static class A { public static void Get(Version id) { } }", "ZTR105", "cannot be read from a URL")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get([FromRoute] int id) { } }", "ZTR105", "no [id]")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get([FromHeader] string tag) { } }", "ZTR105", "[FromHeader] is not supported yet")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get(int[] ids) { } }", "ZTR105", "arrays")]
    [InlineData("Routes/A.cs", "public static class A { public static void Post([FromBody] string a, [FromBody] string b) { } }", "ZTR105", "already reads")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get(ref int page) { } }", "ZTR105", "by reference")]
    [InlineData("Routes/A.cs", "public class Post : Ztrata.Data.Model<Post>; public static class Posts { public static void Get(Post post) { } }", "ZTR105", "no [post]")]
    [InlineData("Routes/[Post].cs", "public class Post : Ztrata.Data.Model<Post, Version>; public static class Posts { public static void Get(Post post) { } }", "ZTR105", "its key cannot be read")]
    [InlineData("Routes/A.cs", "public class Post : Ztrata.Data.Model<Post>; public static class A { public static void Get([Ztrata.Authentication.CurrentUser] Post user) { } }", "ZTR105", "inherits from Authenticatable")]
    [InlineData("Routes/[User].cs", "public class User : Ztrata.Authentication.Authenticatable<User>; public static class A { public static void Get([Ztrata.Authentication.CurrentUser] User user) { } }", "ZTR104", "'user'")]
    [InlineData("Routes/A.cs", "public static class A { public static void Get<T>() { } }", "ZTR106", "generic")]
    [InlineData("Routes/A.cs", "file static class A { public static void Get() { } }", "ZTR106", "not accessible")]
    [InlineData("Routes/A.cs", "file class Secret : Attribute; public static class A { [Secret] public static void Get() { } }", "ZTR106", "[Secret]")]
    public void Reports_Routes_That_Cannot_Be_Mapped(string path, string source, string id, string message)
    {
        var diagnostic = Assert.Single(GeneratorHarness.Run((path, source)).GetRunResult().Diagnostics);

        Assert.Equal(id, diagnostic.Id);
        Assert.Contains(message, diagnostic.GetMessage());
        Assert.EndsWith(path, diagnostic.Location.GetLineSpan().Path);
    }

    [Fact]
    public void Reports_Two_Files_With_The_Same_Url_And_Verb()
    {
        var result = GeneratorHarness.Run(
            ("Routes/Users.cs", "public static class A { public static void Get() { } }"),
            ("Routes/Users/Index.cs", "public static class B { public static void Get() { } public static void Post() { } }")).GetRunResult();

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZTR107", diagnostic.Id);
        Assert.Equal("GET /users is already handled by 'Routes/Users.cs'", diagnostic.GetMessage());
    }

    [Fact]
    public void Allows_The_Same_Url_When_Constraints_Differ()
    {
        var result = GeneratorHarness.Run(
            ("Routes/[Id].cs", "public static class A { public static void Get(int id) { } }"),
            ("Routes/[Slug].cs", "public static class B { public static void Get(string slug) { } }")).GetRunResult();

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Explicit_Sources_May_Share_A_Name_With_The_Path()
    {
        var result = GeneratorHarness.Run(
            ("Routes/[Id].cs", "public static class A { public static void Get([FromRoute(Name = \"id\")] int key, [FromServices] Version id) { } }")).GetRunResult();

        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("Other/A.cs")]
    [InlineData("Features/Routes/A.cs")]
    public void Ignores_Files_Outside_The_Routes_Folder(string path)
    {
        var result = GeneratorHarness.Run((path, "public static class A { public static void Get() { } }")).GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Single(result.GeneratedTrees);
    }

    [Fact]
    public void Moving_Code_Within_A_Route_File_Does_Not_Regenerate_Code()
    {
        const string route = "public static class A { public static void Get(int page) { } }";

        GeneratorHarness.AssertCached(
            GeneratorHarness.Compile(("Routes/A.cs", route)),
            GeneratorHarness.Compile(("Routes/A.cs", "\n\n// A comment\n" + route)));
    }
}
