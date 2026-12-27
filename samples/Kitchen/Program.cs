using Kitchen.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options =>
{
  options.UseData<ApplicationDbContext>(db 
    => db.UseSqlite(builder.Configuration.GetConnectionString("Kitchen") ?? "Data Source=kitchen.db"));

  // If kitchen.db was made before this sample had migrations, delete it once. Its tables came from EnsureCreated().
  options.MigrateAtStartup();
});

var app = builder.Build();

app.UseZtrata();

app.Run();
