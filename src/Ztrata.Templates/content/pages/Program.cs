var builder = WebApplication.CreateBuilder(args);
#if (inertia == "react")
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true;
}));
#else
builder.AddZtrata(options => options.UseInertia());
#endif

var app = builder.Build();
app.UseZtrata();

app.Run();
