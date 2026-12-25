using Bogus;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ztrata.Data.Seeding;

namespace Ztrata.Data.Tests;

public class UserFactory : Factory<User>
{
    protected override User Define(Faker fake) => new() { Name = fake.Name.FullName() };

    public UserFactory InCity(string city) => (UserFactory)With(user => user.Address = new Address { City = city });
}

public class PostFactory : Factory<Post>
{
    protected override Post Define(Faker fake) => new() { Title = fake.Lorem.Sentence() };
}

/// <summary>First by name, but needs the users to be there.</summary>
[SeedOrder(1)]
public class ExtraPostSeeder : IDatabaseSeeder
{
    public async Task SeedAsync(TestDb db, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstAsync(cancellationToken);
        await new PostFactory().With(post => post.UserId = user.Id).CreateManyAsync(db, 2, cancellationToken);
    }
}

public class UserSeeder(TimeProvider clock) : IDatabaseSeeder
{
    public async Task SeedAsync(TestDb db)
    {
        Assert.NotNull(clock);
        Assert.Empty(db.ChangeTracker.Entries());
        await new UserFactory().CreateManyAsync(db, 3);
    }
}

public sealed class SeedingTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private WebApplication _app = null!;
    private AsyncServiceScope _scope;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private TestDb Db => _scope.ServiceProvider.GetRequiredService<TestDb>();

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Token);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(new TestClock());
        builder.AddZtrata(options => options.UseData<TestDb>(db => db.UseSqlite(_connection)));
        _app = builder.Build();
        _scope = _app.Services.CreateAsyncScope();
        await Db.Database.EnsureCreatedAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Seeders_Run_In_Order()
    {
        await _app.Services.SeedDatabaseAsync(Token);

        Assert.Equal((3, 2), (await Db.Users.CountAsync(Token), await Db.Posts.CountAsync(Token)));
    }

    [Fact]
    public async Task Only_The_Named_Seeders_Run()
    {
        await _app.Services.SeedDatabaseAsync(["UserSeeder"], Token);

        Assert.Equal((3, 0), (await Db.Users.CountAsync(Token), await Db.Posts.CountAsync(Token)));
    }

    [Fact]
    public async Task An_Unknown_Seeder_Stops_The_Others_From_Running()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _app.Services.SeedDatabaseAsync(["UserSeeder", "Missing"], Token));

        Assert.Contains("'Missing'. Choose from: UserSeeder, ExtraPostSeeder.", exception.Message);
        Assert.Equal(0, await Db.Users.CountAsync(Token));
    }

    [Fact]
    public async Task Factories_Save_Models_With_Their_Related_Models()
    {
        var user = await new UserFactory()
            .InCity("Pretoria")
            .With(user => user.Posts.AddRange(new PostFactory().MakeMany(2)))
            .CreateAsync(Db, Token);

        Assert.NotEqual(0, user.Id);
        Assert.NotEqual(default, user.CreatedAt);
        Assert.Equal(2, await Db.Posts.CountAsync(post => post.UserId == user.Id, Token));
        Assert.Equal("Pretoria", (await Db.Users.AsNoTracking().SingleAsync(Token)).Address!.City);
    }

    [Fact]
    public void Changes_Apply_In_Order_And_Leave_The_Original_Factory_Alone()
    {
        var users = new UserFactory();
        var changed = users.With(user => user.Name = "Ada").With((user, fake) => user.Name += fake.Random.Int(1, 9));

        Assert.All(changed.MakeMany(3), user => Assert.Matches("^Ada[1-9]$", user.Name));
        Assert.DoesNotContain("Ada", users.WithSeed(1).Make().Name);
    }

    [Fact]
    public void The_Same_Seed_Makes_The_Same_Data()
    {
        static string[] Names(int seed) => [.. new UserFactory().WithSeed(seed).MakeMany(5).Select(user => user.Name)];

        Assert.Equal(Names(1), Names(1));
        Assert.NotEqual(Names(1), Names(2));
        Assert.True(Names(1).Distinct().Count() > 1);
    }
}
