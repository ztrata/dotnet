using System.ComponentModel.DataAnnotations;
using Ztrata.Authentication;

namespace HRM.Data;

public sealed class User : Authenticatable<User>
{
    [MaxLength(100)]
    public required string Name { get; set; }
}
