using CRM.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options => options
    .UseData<ApplicationDbContext>(db => db.UseSqlite(builder.Configuration.GetConnectionString("CRM") ?? "Data Source=crm.db"))
    .MigrateAtStartup());

var app = builder.Build();
app.UseZtrata();

app.Run();
