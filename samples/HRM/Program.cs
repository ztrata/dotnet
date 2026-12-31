using Microsoft.EntityFrameworkCore;
using HRM.Data;

var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite(builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=app.db"))
    .MigrateAtStartup()
    .UseAuthentication<User>()
    .UseMail()
    .UseInertia(inertia =>
    {
        inertia.Vite.Entry = "Resources/app.tsx";
        inertia.Vite.ReactRefresh = true;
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
