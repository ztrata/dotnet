using Microsoft.AspNetCore.Http;

namespace Ztrata.Data.Tests.Routes.Users;

public record Rename(string Name);

public static class UserByKey
{
    public static User Get(User user) => user;

    public static async Task<User> Put(User user, Rename body, TestDb db)
    {
        // Saving works because the model comes from the same context that is injected.
        user.Name = body.Name;
        await user.SaveAsync(db);
        return user;
    }

    public static async Task<IResult> Delete(User user, TestDb db)
    {
        await user.DeleteAsync(db);
        return TypedResults.NoContent();
    }
}
