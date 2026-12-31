using Microsoft.EntityFrameworkCore;

namespace ZtrataApp.Data;

public sealed class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
}
