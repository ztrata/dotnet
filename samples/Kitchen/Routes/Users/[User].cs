using Kitchen.Data;
using Kitchen.Models;

namespace Kitchen.Routes.Users;

public static class UserById
{
    public static User Get(User user) => user;

    public static async Task<IResult> Delete(User user, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        await user.DeleteAsync(db, cancellationToken);
        return TypedResults.NoContent();
    }
}
