using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nirengi.Api.Http;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Core.Health;
using Nirengi.Core.Ingest;
using Nirengi.Infrastructure;
using Nirengi.Infrastructure.Auth;
using Nirengi.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.MapNirengiHangfire(builder.Configuration);

var applyMigrations = builder.Configuration.GetValue("Nirengi:ApplyMigrations", app.Environment.IsDevelopment());
var seedDemoData = builder.Configuration.GetValue("Nirengi:SeedDemoData", app.Environment.IsDevelopment());

if (applyMigrations || seedDemoData)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<NirengiDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    try
    {
        if (await db.Database.CanConnectAsync())
        {
            if (applyMigrations)
            {
                await db.Database.MigrateAsync();
                logger.LogInformation("Migration uygulandı.");
            }

            if (seedDemoData)
            {
                await DemoDataSeeder.SeedAsync(db);
                logger.LogInformation("Demo seed tamam.");
            }
        }
        else
        {
            logger.LogWarning("PostgreSQL'e bağlanılamadı.");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Migration/seed atlandı. API ayakta kalıyor.");
    }
}

app.MapOpenApi();
app.MapScalarApiReference("/docs", options =>
{
    options.WithTitle("Nirengi API");
    options.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

app.MapGet("/", () => Results.Ok(new
{
    name = "Nirengi API",
    status = "ok",
    message = "Bağımsız demo — container hazır.",
    docs = "/docs",
    hangfire = "/hangfire",
    openapi = "/openapi/v1.json",
    auth = "Public GET açık; sync / webhook / app yönetim POST'ları X-Api-Key veya Bearer ister.",
    disclaimer = "Herhangi bir kurumun resmî ürünü değildir."
}));

app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }))
    .WithName("HealthLive")
    .WithTags("Health");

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
})
.WithName("HealthReady")
.WithTags("Health");

var sources = app.MapGroup("/api/v1/sources").WithTags("Sources");

sources.MapGet("/", async (HttpContext http, NirengiDbContext db, CancellationToken ct) =>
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

    return ETagResults.OkWithETag(http, new { items, total = items.Count });
})
.WithName("ListSources");

sources.MapGet("/{code}/runs", async (string code, NirengiDbContext db, CancellationToken ct) =>
{
    var source = await db.Sources.FirstOrDefaultAsync(s => s.Code == code, ct);
    if (source is null)
    {
        return Results.Problem(
            title: "Source bulunamadı",
            detail: $"'{code}' kodlu kaynak yok.",
            statusCode: StatusCodes.Status404NotFound);
    }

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
})
.WithName("ListSourceRuns");

sources.MapPost("/{code}/sync", async (
    string code,
    NirengiDbContext db,
    IIngestService ingest,
    CancellationToken ct) =>
{
    var source = await db.Sources.FirstOrDefaultAsync(s => s.Code == code, ct);
    if (source is null)
    {
        return Results.Problem(
            title: "Source bulunamadı",
            detail: $"'{code}' kodlu kaynak yok.",
            statusCode: StatusCodes.Status404NotFound);
    }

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
})
.WithName("SyncSource")
.RequireApiKey();

app.MapGet("/api/v1/datasets", async (HttpContext http, NirengiDbContext db, CancellationToken ct) =>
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

    return ETagResults.OkWithETag(http, new { items, total = items.Count });
})
.WithName("ListDatasets")
.WithTags("Datasets");

app.MapGet("/api/v1/records", async (
    HttpContext http,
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

    return ETagResults.OkWithETag(http, new { items, page, size, total });
})
.WithName("ListRecords")
.WithTags("Records");

app.MapGet("/api/v1/records/{id:guid}", async (Guid id, HttpContext http, NirengiDbContext db, CancellationToken ct) =>
{
    var record = await db.Records
        .Where(r => r.Id == id)
        .Select(r => new
        {
            r.Id,
            r.ExternalId,
            r.Title,
            r.Summary,
            r.Category,
            r.OccurredAt,
            datasetCode = r.Dataset.Code,
            r.PayloadJson,
            r.ContentHash,
            r.FirstSeenAt,
            r.LastSeenAt
        })
        .FirstOrDefaultAsync(ct);

    if (record is null)
    {
        return Results.Problem(
            title: "Kayıt bulunamadı",
            detail: $"Id={id}",
            statusCode: StatusCodes.Status404NotFound);
    }

    return ETagResults.OkWithETag(http, record);
})
.WithName("GetRecord")
.WithTags("Records");

var appsApi = app.MapGroup("/api/v1/apps").WithTags("Apps");

appsApi.MapGet("/", async (HttpContext http, NirengiDbContext db, CancellationToken ct) =>
{
    var items = await db.CatalogApps
        .Where(a => a.IsEnabled)
        .OrderBy(a => a.SortOrder)
        .ThenBy(a => a.Name)
        .Select(a => new
        {
            a.Id,
            a.Code,
            a.Name,
            a.Owner,
            a.Url,
            a.HealthUrl,
            healthStatus = a.HealthStatus.ToString(),
            a.LastCheckedAt,
            a.LastError
        })
        .ToListAsync(ct);

    return ETagResults.OkWithETag(http, new { items, total = items.Count });
})
.WithName("ListApps");

appsApi.MapPost("/{code}/health-check", async (
    string code,
    NirengiDbContext db,
    IAppHealthChecker checker,
    CancellationToken ct) =>
{
    var catalogApp = await db.CatalogApps.FirstOrDefaultAsync(a => a.Code == code, ct);
    if (catalogApp is null)
    {
        return Results.Problem(
            title: "Uygulama bulunamadı",
            detail: $"'{code}' kodlu uygulama yok.",
            statusCode: StatusCodes.Status404NotFound);
    }

    var checkedApp = await checker.CheckAsync(catalogApp.Id, ct);
    return Results.Ok(new
    {
        checkedApp.Code,
        checkedApp.Name,
        healthStatus = checkedApp.HealthStatus.ToString(),
        checkedApp.LastCheckedAt,
        checkedApp.LastError
    });
})
.WithName("CheckAppHealth")
.RequireApiKey();

var webhooks = app.MapGroup("/api/v1/webhooks").WithTags("Webhooks").RequireApiKey();

webhooks.MapGet("/", async (NirengiDbContext db, CancellationToken ct) =>
{
    var items = await db.WebhookEndpoints
        .OrderByDescending(w => w.CreatedAt)
        .Select(w => new
        {
            w.Id,
            w.Name,
            w.Url,
            w.IsEnabled,
            w.CreatedAt
        })
        .ToListAsync(ct);

    return Results.Ok(new { items, total = items.Count });
})
.WithName("ListWebhooks");

webhooks.MapPost("/", async (
    [FromBody] CreateWebhookRequest body,
    NirengiDbContext db,
    CancellationToken ct) =>
{
    if (body is null
        || string.IsNullOrWhiteSpace(body.Name)
        || string.IsNullOrWhiteSpace(body.Url)
        || string.IsNullOrWhiteSpace(body.Secret))
    {
        return Results.Problem(
            title: "Geçersiz istek",
            detail: "name, url ve secret zorunlu.",
            statusCode: StatusCodes.Status400BadRequest);
    }

    try
    {
        var endpoint = WebhookEndpoint.Create(body.Name, body.Url, body.Secret);
        db.WebhookEndpoints.Add(endpoint);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/v1/webhooks/{endpoint.Id}", new
        {
            endpoint.Id,
            endpoint.Name,
            endpoint.Url,
            endpoint.IsEnabled,
            endpoint.CreatedAt
        });
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(
            title: "Geçersiz webhook",
            detail: ex.Message,
            statusCode: StatusCodes.Status400BadRequest);
    }
})
.WithName("CreateWebhook");

webhooks.MapDelete("/{id:guid}", async (Guid id, NirengiDbContext db, CancellationToken ct) =>
{
    var endpoint = await db.WebhookEndpoints.FirstOrDefaultAsync(w => w.Id == id, ct);
    if (endpoint is null)
    {
        return Results.Problem(
            title: "Webhook bulunamadı",
            detail: $"Id={id}",
            statusCode: StatusCodes.Status404NotFound);
    }

    db.WebhookEndpoints.Remove(endpoint);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
})
.WithName("DeleteWebhook");

app.Run();

public sealed record CreateWebhookRequest(string Name, string Url, string Secret);

public partial class Program;
