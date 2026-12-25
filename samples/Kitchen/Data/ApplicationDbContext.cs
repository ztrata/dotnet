using Kitchen.Models;
using Microsoft.EntityFrameworkCore;

namespace Kitchen.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Post> Posts => Set<Post>();
}
