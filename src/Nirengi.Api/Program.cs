var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    name = "Nirengi API",
    status = "bootstrapping",
    message = "Bağımsız demo — iskelet kuruluyor."
}));

app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }));

app.Run();

// Integration testler WebApplicationFactory için bu partial marker'a ihtiyaç duyar.
public partial class Program;
