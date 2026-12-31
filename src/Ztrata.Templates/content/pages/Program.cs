#if (reactAuth)
using Microsoft.EntityFrameworkCore;
using ZtrataApp.Data;

#endif
var builder = WebApplication.CreateBuilder(args);
#if (inertia == "react")
#if (reactAuth)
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
#else
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true;
}));
#endif
#else
builder.AddZtrata(options => options.UseInertia());
#endif

var app = builder.Build();
#if (reactAuth)
app.Use(async (context, next) =>
{
    // Account pages can contain private details or a link token. Keep the referrer
    // for same-origin form validation redirects.
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    await next(context);
});
#endif
app.UseZtrata();

app.Run();
