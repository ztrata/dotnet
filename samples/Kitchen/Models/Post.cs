using Ztrata.Data;

namespace Kitchen.Models;

public class Post : Model<Post>, ISoftDeletes
{
    [BelongsTo<User>]
    public int UserId { get; set; }

    public required string Title { get; set; }

    public required string Body { get; set; }

    public DateTime? DeletedAt { get; set; }
}
