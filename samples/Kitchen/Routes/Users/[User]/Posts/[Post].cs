using Kitchen.Data;
using Kitchen.Models;

namespace Kitchen.Routes.Users.Posts;

public static class PostById
{
    public static Post Get(User user, Post post) => post;

    public static async Task<IResult> Delete(User user, Post post, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        await post.DeleteAsync(db, cancellationToken);
        return TypedResults.NoContent();
    }
}
