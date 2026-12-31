using System.ComponentModel.DataAnnotations;
using Ztrata.Data;

namespace HRM.Data;

public sealed class Employee : Model<Employee>
{
    [BelongsTo<User>]
    public int OwnerId { get; set; }

    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(120)]
    public required string Department { get; set; }

    [MaxLength(256)]
    public required string WorkEmail { get; set; }
}
