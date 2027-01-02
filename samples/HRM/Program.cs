using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using HRM.Data;
using HRM.Models;

var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options => options
  .UseData<ApplicationDbContext>(db => db.UseSqlite(builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=app.db"))
    .MigrateAtStartup()
  .UseAuthentication<User>()
  .UseMail()
  .UseInertia(inertia =>
  {
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true;
    inertia.Share(async context =>
    {
      var users = context.RequestServices.GetRequiredService<UserManager<User>>();
      var user = await users.GetUserAsync(context.User);
      return new
      {
        Auth = new { User = user is null ? null : new { user.Id, user.Name, user.Email } },
        SidebarOpen = context.Request.Cookies["sidebar_state"] != "false",
      };
    });
  }));

var app = builder.Build();
app.Use(async (context, next) =>
{
  // Account pages can contain private details or a link token. Keep the referrer
  // for same-origin form validation redirects.
  context.Response.Headers.CacheControl = "no-store";
  context.Response.Headers["Referrer-Policy"] = "same-origin";
  await next(context);
});
app.UseZtrata();

app.Run();
