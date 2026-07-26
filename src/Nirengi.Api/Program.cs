using Microsoft.EntityFrameworkCore;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Core.Ingest;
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
            await DemoDataSeeder.SeedAsync(db);
            logger.LogInformation("Veritabanı migration + seed tamam.");
        }
        else
        {
            logger.LogWarning("PostgreSQL'e bağlanılamadı. `docker compose up -d` çalıştırın.");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Migration/seed atlandı (DB hazır değil). API ayakta kalıyor.");
    }
}

app.MapGet("/", () => Results.Ok(new
{
    name = "Nirengi API",
    status = "ok",
    message = "Bağımsız demo — ingest hattı hazır.",
    disclaimer = "Herhangi bir kurumun resmî ürünü değildir."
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

var sources = app.MapGroup("/api/v1/sources");

sources.MapGet("/", async (NirengiDbContext db, CancellationToken ct) =>
{
    var items = await db.Sources
        .OrderBy(s => s.Name)
        .Select(s => new
        {
            s.Id,
            s.Code,
            s.Name,
            type = s.Type.ToString(),
            s.BaseUrl,
            s.IsEnabled,
            s.License,
            s.Attribution
        })
        .ToListAsync(ct);

    return Results.Ok(new { items, total = items.Count });
});

sources.MapGet("/{code}/runs", async (string code, NirengiDbContext db, CancellationToken ct) =>
{
    var source = await db.Sources.FirstOrDefaultAsync(s => s.Code == code, ct);
    if (source is null)
        return Results.NotFound(new { title = "Source bulunamadı", code });

    var items = await db.SourceRuns
        .Where(r => r.SourceId == source.Id)
        .OrderByDescending(r => r.StartedAt)
        .Take(20)
        .Select(r => new
        {
            r.Id,
            status = r.Status.ToString(),
            r.StartedAt,
            r.FinishedAt,
            r.ItemsFetched,
            r.ItemsUpserted,
            r.ItemsSkipped,
            r.DurationMs,
            r.Error
        })
        .ToListAsync(ct);

    return Results.Ok(new { source = source.Code, items });
});

sources.MapPost("/{code}/sync", async (
    string code,
    NirengiDbContext db,
    IIngestService ingest,
    CancellationToken ct) =>
{
    var source = await db.Sources.FirstOrDefaultAsync(s => s.Code == code, ct);
    if (source is null)
        return Results.NotFound(new { title = "Source bulunamadı", code });

    var run = await ingest.SyncAsync(source.Id, ct);

    var body = new
    {
        source = source.Code,
        run.Id,
        status = run.Status.ToString(),
        run.ItemsFetched,
        run.ItemsUpserted,
        run.ItemsSkipped,
        run.DurationMs,
        run.Error
    };

    return run.Status == SourceRunStatus.Succeeded
        ? Results.Ok(body)
        : Results.Json(body, statusCode: StatusCodes.Status502BadGateway);
});

app.MapGet("/api/v1/datasets", async (NirengiDbContext db, CancellationToken ct) =>
{
    var items = await db.Datasets
        .OrderBy(d => d.Title)
        .Select(d => new
        {
            d.Id,
            d.Code,
            d.Title,
            d.Category,
            d.License,
            d.UpdatedAt,
            recordCount = d.Records.Count
        })
        .ToListAsync(ct);

    return Results.Ok(new { items, total = items.Count });
});

app.MapGet("/api/v1/records", async (
    NirengiDbContext db,
    string? dataset,
    int page = 1,
    int size = 20,
    CancellationToken ct = default) =>
{
    page = Math.Max(1, page);
    size = Math.Clamp(size, 1, 100);

    var query = db.Records.AsQueryable();
    if (!string.IsNullOrWhiteSpace(dataset))
        query = query.Where(r => r.Dataset.Code == dataset);

    var total = await query.CountAsync(ct);
    var items = await query
        .OrderByDescending(r => r.LastSeenAt)
        .Skip((page - 1) * size)
        .Take(size)
        .Select(r => new
        {
            r.Id,
            r.ExternalId,
            r.Title,
            r.Summary,
            r.Category,
            r.OccurredAt,
            datasetCode = r.Dataset.Code,
            r.ContentHash,
            r.FirstSeenAt,
            r.LastSeenAt
        })
        .ToListAsync(ct);

    return Results.Ok(new { items, page, size, total });
});

app.Run();

public partial class Program;
