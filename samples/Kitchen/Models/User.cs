using Ztrata.Data;

namespace Kitchen.Models;

public class User : Model<User>, ISoftDeletes
{
    public required string Name { get; set; }

    public DateTime? DeletedAt { get; set; }
}
