namespace Ztrata.Data.Tests.Routes.Posts;

public static class PostByKey
{
    public static string Get(Post? post) => post?.Title ?? "none";
}
