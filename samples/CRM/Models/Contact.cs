using System.ComponentModel.DataAnnotations;
using Ztrata.Data;

namespace CRM.Models;

public sealed class Contact : Model<Contact>, ISoftDeletes
{
    [BelongsTo<Company>]
    public int CompanyId { get; set; }

    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(256)]
    public required string Email { get; set; }

    public DateTime? DeletedAt { get; set; }
}
