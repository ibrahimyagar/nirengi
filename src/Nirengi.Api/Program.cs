using Microsoft.EntityFrameworkCore;
using Nirengi.Infrastructure;
using Nirengi.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<NirengiDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    try
    {
        if (await db.Database.CanConnectAsync())
        {
            await db.Database.MigrateAsync();
            logger.LogInformation("Veritabanı migration uygulandı.");
        }
        else
        {
            logger.LogWarning("PostgreSQL'e bağlanılamadı. `docker compose up -d` çalıştırın.");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Migration atlandı (DB hazır değil). API ayakta kalıyor.");
    }
}

app.MapGet("/", () => Results.Ok(new
{
    name = "Nirengi API",
    status = "ok",
    message = "Bağımsız demo — domain + PostgreSQL hazır."
}));

app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }));

app.MapGet("/health/ready", async (NirengiDbContext db, CancellationToken ct) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(ct);
        return canConnect
            ? Results.Ok(new { status = "ready", database = true })
            : Results.Json(new { status = "not-ready", database = false }, statusCode: 503);
    }
    catch
    {
        return Results.Json(new { status = "not-ready", database = false }, statusCode: 503);
    }
});

app.Run();

public partial class Program;
