namespace Ztrata.Data.Tests.Routes.Users;

public static class PostByUser
{
    // Not in the order of the path, which must not matter.
    public static string Get(Post post, User user) => $"{user.Name}: {post.Title}";

    public static string Delete(User? user, Post? post) => $"{user?.Name ?? "none"}: {post?.Title ?? "none"}";
}
