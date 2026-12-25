var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata();

var app = builder.Build();
app.UseZtrata();

app.Run();
