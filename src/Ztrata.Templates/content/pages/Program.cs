#if (accountAuth)
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZtrataApp.Data;

#endif
var builder = WebApplication.CreateBuilder(args);
#if (accountAuth)
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite(builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=app.db"))
    .MigrateAtStartup()
    .UseAuthentication<User>()
    .UseMail()
    .UseInertia(inertia =>
    {
#if (inertia == "react")
        inertia.Vite.Entry = "Resources/app.tsx";
        inertia.Vite.ReactRefresh = true;
#endif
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
#else
#if (inertia == "react")
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true;
}));
#else
builder.AddZtrata(options => options.UseInertia());
#endif
#endif

var app = builder.Build();
#if (accountAuth)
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
