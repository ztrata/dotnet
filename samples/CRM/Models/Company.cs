using System.ComponentModel.DataAnnotations;
using Ztrata.Data;

namespace CRM.Models;

public sealed class Company : Model<Company>, ISoftDeletes
{
    [MaxLength(120)]
    public required string Name { get; set; }

    public DateTime? DeletedAt { get; set; }
}
