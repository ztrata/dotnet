using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ztrata.Data;

namespace Ztrata.Authentication.Tests;

/// <summary>Uses the storage through Identity's own <see cref="UserManager{TUser}"/>.</summary>
public abstract class UserStoreContract<TUser, TKey>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    private protected static CancellationToken Token => TestContext.Current.CancellationToken;

    protected abstract TUser Create(string email);

    private protected static Task<AuthApp> StartAsync() => AuthApp.StartAsync(static options => options.UseAuthentication<TUser, TKey>());

    [Fact]
    public async Task Users_Are_Found_By_Id_And_By_Email_Whatever_Its_Case()
    {
        await using var app = await StartAsync();
        var id = "";
        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = Create("Ada@example.com");
            AssertSuccess(await users.CreateAsync(user, AuthApp.Password));
            id = await users.GetUserIdAsync(user);
        });

        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = await users.FindByIdAsync(id);
            Assert.Equal("Ada@example.com", user?.Email);
            Assert.Same(user, await users.FindByEmailAsync("ada@EXAMPLE.com"));
            Assert.Same(user, await users.FindByNameAsync("ada@example.com"));
            Assert.Same(user, Assert.Single(users.Users.ToArray()));
            Assert.Null(await users.FindByIdAsync("not a key"));
            Assert.Null(await users.FindByEmailAsync("eve@example.com"));
        });
    }

    [Fact]
    public async Task Passwords_Emails_And_Tokens_Work()
    {
        await using var app = await StartAsync();
        await app.UseAsync<UserManager<TUser>>(async users => AssertSuccess(await users.CreateAsync(Create("ada@example.com"), AuthApp.Password)));

        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = (await users.FindByEmailAsync("ada@example.com"))!;
            Assert.True(await users.CheckPasswordAsync(user, AuthApp.Password));
            Assert.False(await users.CheckPasswordAsync(user, "wrong"));

            AssertSuccess(await users.ConfirmEmailAsync(user, await users.GenerateEmailConfirmationTokenAsync(user)));
            Assert.True(user.EmailConfirmed);

            var stamp = user.SecurityStamp;
            var reset = await users.GeneratePasswordResetTokenAsync(user);
            AssertSuccess(await users.ResetPasswordAsync(user, reset, "a new password"));
            Assert.NotEqual(stamp, user.SecurityStamp);
            Assert.False((await users.ResetPasswordAsync(user, reset, "another password")).Succeeded);

            AssertSuccess(await users.SetEmailAsync(user, "Lovelace@example.com"));
            Assert.False(user.EmailConfirmed);
        });

        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = (await users.FindByEmailAsync("lovelace@example.com"))!;
            Assert.True(await users.CheckPasswordAsync(user, "a new password"));
            Assert.Null(await users.FindByEmailAsync("ada@example.com"));

            AssertSuccess(await users.DeleteAsync(user));
            Assert.Null(await users.FindByEmailAsync("lovelace@example.com"));
        });
    }

    [Fact]
    public async Task Lockout_Is_Stored()
    {
        await using var app = await StartAsync();
        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = Create("ada@example.com");
            AssertSuccess(await users.CreateAsync(user));
            for (var i = 0; i < 5; i++)
            {
                AssertSuccess(await users.AccessFailedAsync(user));
            }
        });

        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            var user = (await users.FindByEmailAsync("ada@example.com"))!;
            Assert.True(await users.IsLockedOutAsync(user));
            Assert.Equal(0, user.AccessFailedCount);

            AssertSuccess(await users.SetLockoutEndDateAsync(user, null));
            Assert.False(await users.IsLockedOutAsync(user));
        });
    }

    [Fact]
    public async Task Of_Two_Changes_At_Once_The_Second_Fails()
    {
        await using var app = await StartAsync();
        await app.UseAsync<UserManager<TUser>>(async users => AssertSuccess(await users.CreateAsync(Create("ada@example.com"), AuthApp.Password)));

        await app.UseAsync<UserManager<TUser>>(async first =>
        {
            var user = (await first.FindByEmailAsync("ada@example.com"))!;
            await app.UseAsync<UserManager<TUser>>(async second =>
            {
                var same = (await second.FindByEmailAsync("ada@example.com"))!;
                AssertSuccess(await second.ChangePasswordAsync(same, AuthApp.Password, "a new password"));
            });

            var result = await first.SetEmailAsync(user, "eve@example.com");
            Assert.Equal("ConcurrencyFailure", Assert.Single(result.Errors).Code);
        });

        await app.UseAsync<UserManager<TUser>>(async users => Assert.NotNull(await users.FindByEmailAsync("ada@example.com")));
    }

    [Fact]
    public async Task Users_From_Another_Scope_Can_Be_Changed()
    {
        await using var app = await StartAsync();
        var user = Create("ada@example.com");
        await app.UseAsync<UserManager<TUser>>(async users => AssertSuccess(await users.CreateAsync(user, AuthApp.Password)));
        await app.UseAsync<UserManager<TUser>>(async users => AssertSuccess(await users.SetEmailAsync(user, "bob@example.com")));
        await app.UseAsync<UserManager<TUser>>(async users => Assert.NotNull(await users.FindByEmailAsync("bob@example.com")));
    }

    [Fact]
    public async Task Emails_Are_Unique_Even_If_Two_Users_Register_At_Once()
    {
        await using var app = await StartAsync();
        await app.UseAsync<UserManager<TUser>>(async users =>
        {
            AssertSuccess(await users.CreateAsync(Create("ada@example.com")));
            var result = await users.CreateAsync(Create("ADA@example.com"));
            Assert.Equal("DuplicateEmail", Assert.Single(result.Errors).Code);
        });

        // Past the validator, as when both have checked before either is saved.
        await app.UseAsync<IUserStore<TUser>>(async store =>
        {
            var result = await store.CreateAsync(Create("ADA@example.com"), Token);
            Assert.Equal("DuplicateEmail", Assert.Single(result.Errors).Code);

            // The context isn't left with a user that it can't save.
            Assert.True((await store.CreateAsync(Create("bob@example.com"), Token)).Succeeded);
        });

        await app.UseAsync<IUserStore<TUser>>(async store =>
        {
            var bob = (await store.FindByNameAsync("BOB@EXAMPLE.COM", Token))!;
            bob.Email = "Ada@example.com";
            Assert.Equal("DuplicateEmail", Assert.Single((await store.UpdateAsync(bob, Token)).Errors).Code);
        });
    }

    private protected static void AssertSuccess(IdentityResult result) => Assert.True(result.Succeeded, result.ToString());
}

public sealed class IntUserStoreTests : UserStoreContract<User, int>
{
    protected override User Create(string email) => new() { Name = "Ada", Email = email };

    [Fact]
    public async Task Users_Saved_As_Models_Are_Unique_And_Can_Be_Found()
    {
        await using var app = await StartAsync();
        await app.UseAsync<TestDb>(db => Create("Ada@example.com").SaveAsync(db, Token));

        await app.UseAsync<UserManager<User>>(async users =>
            AssertSuccess(await users.AddPasswordAsync((await users.FindByEmailAsync("ada@example.com"))!, AuthApp.Password)));
        await app.UseAsync<TestDb>(db => Assert.ThrowsAsync<DbUpdateException>(() => Create("ADA@example.com").SaveAsync(db, Token)));
    }

    [Fact]
    public async Task Emails_Of_Soft_Deleted_Users_Stay_Taken()
    {
        await using var app = await StartAsync();
        var user = await app.AddUserAsync();
        await app.UseAsync<UserManager<User>>(async users => AssertSuccess(await users.DeleteAsync((await users.FindByEmailAsync(user.Email))!)));

        await app.UseAsync<TestDb>(async db => Assert.NotNull((await db.Users.WithDeleted().SingleAsync(Token)).DeletedAt));
        await app.UseAsync<UserManager<User>>(async users =>
            Assert.Equal("DuplicateEmail", Assert.Single((await users.CreateAsync(Create(user.Email))).Errors).Code));
    }
}

public sealed class GuidUserStoreTests : UserStoreContract<Member, Guid>
{
    protected override Member Create(string email) => new() { Email = email };
}

public sealed class CustomKeyUserStoreTests : UserStoreContract<Staff, StaffId>
{
    protected override Staff Create(string email) => new() { Id = new(Guid.NewGuid()), Email = email };
}
