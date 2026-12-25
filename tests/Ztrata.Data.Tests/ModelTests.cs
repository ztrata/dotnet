using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Data.Tests;

public sealed class ModelTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly TestClock _clock = new();
    private WebApplication _app = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Token);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(_clock);
        builder.AddZtrata(options => options.UseData<TestDb>(db => db.UseSqlite(_connection)));
        _app = builder.Build();
        await InScope(db => db.Database.EnsureCreatedAsync(Token));
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Saving_Sets_Timestamps()
    {
        var created = _clock.Now.UtcDateTime;
        var id = await AddUser();
        _clock.Now += TimeSpan.FromHours(1);

        await InScope(async db =>
        {
            var user = (await User.FindAsync(db, id, Token))!;
            Assert.Equal((created, created), (user.CreatedAt, user.UpdatedAt));
            Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);

            await user.SaveAsync(db, Token);
            Assert.Equal(created, user.UpdatedAt);

            user.Name = "Grace";
            await user.SaveAsync(db, Token);
        });

        await InScope(async db =>
        {
            var user = (await User.FindAsync(db, id, Token))!;
            Assert.Equal((created, _clock.Now.UtcDateTime), (user.CreatedAt, user.UpdatedAt));
        });
    }

    [Fact]
    public async Task Synchronous_Saves_Set_Timestamps_Too() => await InScope(db =>
    {
        var user = new User { Name = "Ada" };
        db.Add(user);
        db.SaveChanges();

        Assert.Equal(_clock.Now.UtcDateTime, user.CreatedAt);
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Soft_Deleted_Models_Are_Hidden_But_Kept(bool useModel)
    {
        var id = await AddUser();
        await InScope(async db =>
        {
            var user = (await User.FindAsync(db, id, Token))!;
            if (useModel)
            {
                await user.DeleteAsync(db, Token);
            }
            else
            {
                db.Remove(user);
                await db.SaveChangesAsync(Token);
            }

            // Still tracked here, but must not be found.
            Assert.Null(await User.FindAsync(db, id, Token));
        });

        await InScope(async db =>
        {
            Assert.Null(await User.FindAsync(db, id, Token));
            Assert.Empty(await User.Query(db).ToListAsync(Token));

            var user = await User.Query(db).WithDeleted().SingleAsync(Token);
            Assert.Equal(_clock.Now.UtcDateTime, user.DeletedAt);
            Assert.Equal(DateTimeKind.Utc, user.DeletedAt!.Value.Kind);
            Assert.Equal("London", user.Address?.City);

            await user.RestoreAsync(db, Token);
        });

        await InScope(async db => Assert.NotNull(await User.FindAsync(db, id, Token)));
    }

    [Fact]
    public async Task Soft_Deleting_Leaves_Loaded_Related_Models_Alone()
    {
        var id = await AddUser("Ada", "Hello");
        await InScope(async db => await (await LoadWithPosts(db, id)).DeleteAsync(db, Token));

        await InScope(async db => Assert.Single(await Post.Query(db).ToListAsync(Token)));
    }

    [Fact]
    public async Task Removing_A_Soft_Deleted_Model_Never_Deletes_Related_Models()
    {
        var id = await AddUser("Ada", "Hello");
        await InScope(async db =>
        {
            db.Remove(await LoadWithPosts(db, id));
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
            Assert.Contains("'Post'", exception.Message);
        });

        await InScope(async db =>
        {
            Assert.NotNull(await User.FindAsync(db, id, Token));
            Assert.Single(await Post.Query(db).ToListAsync(Token));
        });
    }

    [Fact]
    public async Task Removing_A_Soft_Deleted_Model_Never_Unlinks_Related_Models()
    {
        var user = new User { Name = "Ada", Notes = { new Note() } };
        await InScope(db => user.SaveAsync(db, Token));

        await InScope(async db =>
        {
            db.Remove(await User.Query(db).Include(user => user.Notes).SingleAsync(Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
        });

        await InScope(async db => Assert.Equal(user.Id, (await Note.Query(db).SingleAsync(Token)).UserId));
    }

    [Fact]
    public async Task Force_Delete_Removes_The_Row()
    {
        var id = await AddUser("Ada", "Hello");
        await InScope(async db => await (await LoadWithPosts(db, id)).ForceDeleteAsync(db, Token));

        await InScope(async db =>
        {
            Assert.Empty(await User.Query(db).WithDeleted().ToListAsync(Token));
            Assert.Empty(await Post.Query(db).ToListAsync(Token));
        });
    }

    [Fact]
    public async Task Models_Without_Soft_Deletes_Are_Deleted()
    {
        await AddUser("Ada", "Hello");
        await InScope(async db => await (await Post.Query(db).SingleAsync(Token)).DeleteAsync(db, Token));

        await InScope(async db => Assert.Empty(await Post.Query(db).ToListAsync(Token)));
    }

    [Fact]
    public async Task Including_Deleted_Models_Keeps_Other_Filters()
    {
        await AddUser("hidden");

        await InScope(async db => Assert.Empty(await User.Query(db).WithDeleted().ToListAsync(Token)));
    }

    private static Task<User> LoadWithPosts(TestDb db, int id) =>
        User.Query(db).Include(user => user.Posts).SingleAsync(user => user.Id == id, Token);

    private async Task<int> AddUser(string name = "Ada", params string[] posts)
    {
        var user = new User { Name = name, Address = new() { City = "London" } };
        user.Posts.AddRange(posts.Select(title => new Post { Title = title }));
        await InScope(db => user.SaveAsync(db, Token));
        return user.Id;
    }

    private async Task InScope(Func<TestDb, Task> action)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<TestDb>());
    }
}
