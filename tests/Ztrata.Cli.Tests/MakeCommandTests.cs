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
    [InlineData("make:mail", "../Welcome")]
    [InlineData("make:mail", "my-mail")]
    [InlineData("make:mail", "Mail")]
    [InlineData("make:mail", "Orders/Mail")]
    [InlineData("make:factory", "../User")]
    [InlineData("make:factory", "Factory")]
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

    [Theory]
    [InlineData("Welcome")]
    [InlineData("welcome")]
    [InlineData("WelcomeMail")]
    [InlineData("Mail/WelcomeMail.cs")]
    public async Task Make_Mail_Creates_A_Mailable_And_Its_Component(string name)
    {
        var (exitCode, output, error) = await _cli.RunAsync("make:mail", name);

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Equal("Created Mail/WelcomeMail.cs\nCreated Emails/WelcomeEmail.razor\n", output.ReplaceLineEndings("\n"));
        Assert.Equal(
            """
            using my_app.Emails;
            using Ztrata.Mail;

            namespace my_app.Mail;

            public class WelcomeMail(string email) : Mailable
            {
                protected override void Build(MailBuilder mail) => mail
                    .To(email)
                    .Subject("Welcome")
                    .View<WelcomeEmail>();
            }

            """.ReplaceLineEndings("\n"),
            _cli.Read("Mail/WelcomeMail.cs"));
        Assert.Equal(
            """
            @namespace my_app.Emails
            @using my_app.Mail
            @using Ztrata.Mail
            @layout MailLayout

            <h1>Welcome</h1>

            @code {
                [Parameter, EditorRequired]
                public required WelcomeMail Mail { get; set; }
            }

            """.ReplaceLineEndings("\n"),
            _cli.Read("Emails/WelcomeEmail.razor"));
    }

    [Fact]
    public async Task Make_Mail_Uses_The_Same_Subfolder_For_Both_Files()
    {
        var (exitCode, _, _) = await _cli.RunAsync("make:mail", "Orders/OrderShipped");

        Assert.Equal(0, exitCode);
        var mail = _cli.Read("Mail/Orders/OrderShippedMail.cs");
        Assert.Contains("using my_app.Emails.Orders;", mail);
        Assert.Contains("namespace my_app.Mail.Orders;", mail);
        Assert.Contains(".Subject(\"Order Shipped\")", mail);
        var component = _cli.Read("Emails/Orders/OrderShippedEmail.razor");
        Assert.Contains("@namespace my_app.Emails.Orders\n@using my_app.Mail.Orders\n", component);
    }

    [Theory]
    [InlineData("Mail/WelcomeMail.cs", "Emails/WelcomeEmail.razor")]
    [InlineData("Emails/WelcomeEmail.razor", "Mail/WelcomeMail.cs")]
    public async Task Make_Mail_Writes_Nothing_If_Either_File_Exists(string existing, string other)
    {
        await WriteAsync(existing, "mine");

        var (exitCode, output, error) = await _cli.RunAsync("make:mail", "Welcome");
        Assert.Equal((1, ""), (exitCode, output));
        Assert.Contains($"{existing} already exists. Use --force", error);
        Assert.Equal("mine", _cli.Read(existing));
        Assert.False(File.Exists(Path.Combine(_cli.Folder, other)));

        (exitCode, _, _) = await _cli.RunAsync("make:mail", "Welcome", "--force");
        Assert.Equal(0, exitCode);
        Assert.Contains("WelcomeMail", _cli.Read(existing));
        Assert.Contains("WelcomeMail", _cli.Read(other));
    }

    [Fact]
    public async Task Make_Mail_Does_Not_Replace_Files_Added_While_It_Runs()
    {
        var results = await Task.WhenAll(_cli.RunAsync("make:mail", "Welcome"), _cli.RunAsync("make:mail", "WelcomeMail"));

        Assert.Single(results, static result => result.ExitCode == 0);
        var failed = Assert.Single(results, static result => result.ExitCode == 1);
        Assert.Equal("", failed.Output);
        Assert.Contains("--force", failed.Error);
        Assert.Contains("class WelcomeMail", _cli.Read("Mail/WelcomeMail.cs"));
        Assert.Contains("WelcomeMail Mail", _cli.Read("Emails/WelcomeEmail.razor"));
    }

    [Theory]
    [InlineData]
    [InlineData("--force")]
    public async Task Make_Mail_Writes_Nothing_If_A_Folder_Is_In_The_Way(params string[] options)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_cli.Folder, "Emails", "WelcomeEmail.razor"));

        var (exitCode, output, error) = await _cli.RunAsync(["make:mail", "Welcome", .. options]);
        Assert.Equal((1, ""), (exitCode, output));
        Assert.Contains("Emails/WelcomeEmail.razor is a folder", error);
        Assert.False(File.Exists(Path.Combine(_cli.Folder, "Mail", "WelcomeMail.cs")));

        folder.Delete();
        (exitCode, _, _) = await _cli.RunAsync("make:mail", "Welcome");
        Assert.Equal(0, exitCode);
    }

    [Fact]
    public async Task Make_Mail_Undoes_The_First_File_If_The_Second_Fails()
    {
        // A file called Emails means that the folder can't be created.
        await WriteAsync("Emails", "mine");

        var (exitCode, output, error) = await _cli.RunAsync("make:mail", "Welcome");
        Assert.Equal((1, ""), (exitCode, output));
        Assert.NotEmpty(error);
        Assert.False(File.Exists(Path.Combine(_cli.Folder, "Mail", "WelcomeMail.cs")));

        await WriteAsync("Mail/WelcomeMail.cs", "mine");
        (exitCode, _, _) = await _cli.RunAsync("make:mail", "Welcome", "--force");
        Assert.Equal(1, exitCode);
        Assert.Equal("mine", _cli.Read("Mail/WelcomeMail.cs"));
    }

    [Theory]
    [InlineData("User")]
    [InlineData("UserFactory")]
    [InlineData("Factories/UserFactory.cs")]
    public async Task Make_Factory_Finds_The_Model(string name)
    {
        await WriteAsync("Models/User.cs", "namespace my_app.Models;\n\npublic sealed class User : Model<User>;");
        await WriteAsync("Models/UserRole.cs", "namespace my_app.Roles;\n\npublic class UserRole;");
        await WriteAsync("obj/User.cs", "namespace Generated;\n\npublic class User;");

        var (exitCode, _, error) = await _cli.RunAsync("make:factory", name);

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Equal(
            """
            using Bogus;
            using my_app.Models;
            using Ztrata.Data.Seeding;

            namespace my_app.Factories;

            public class UserFactory : Factory<User>
            {
                protected override User Define(Faker fake) => new()
                {
                    // Name = fake.Name.FullName(),
                };
            }

            """.ReplaceLineEndings("\n"),
            _cli.Read("Factories/UserFactory.cs"));
    }

    [Theory]
    [InlineData("namespace my_app;\n\npublic class User;")]
    [InlineData("public class Other;")]
    public async Task Make_Factory_Leaves_Out_A_Using_It_Does_Not_Need(string source)
    {
        await WriteAsync("User.cs", source);

        var (exitCode, _, _) = await _cli.RunAsync("make:factory", "User");

        Assert.Equal(0, exitCode);
        Assert.StartsWith("using Bogus;\nusing Ztrata.Data.Seeding;\n\nnamespace", _cli.Read("Factories/UserFactory.cs"));
    }

    [Fact]
    public async Task Db_Seed_Needs_The_Seeding_Package()
    {
        var (exitCode, _, error) = await _cli.RunAsync("db:seed");

        Assert.Equal(1, exitCode);
        Assert.Contains("dotnet add package Ztrata.Data.Seeding", error);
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

    private async Task WriteAsync(string path, string content)
    {
        var file = Path.Combine(_cli.Folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, content, TestContext.Current.CancellationToken);
    }
}
