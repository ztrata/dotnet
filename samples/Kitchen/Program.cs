using Kitchen.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options =>
{
  options.UseData<ApplicationDbContext>(db 
    => db.UseSqlite(builder.Configuration.GetConnectionString("Kitchen") ?? "Data Source=kitchen.db"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
  scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
}

app.UseZtrata();

app.Run();
