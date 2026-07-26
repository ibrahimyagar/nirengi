using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Core.Health;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Health;

public sealed class AppHealthChecker(
    NirengiDbContext db,
    IHttpClientFactory httpClientFactory,
    ILogger<AppHealthChecker> logger) : IAppHealthChecker
{
    public async Task<CatalogApp> CheckAsync(Guid appId, CancellationToken cancellationToken = default)
    {
        var app = await db.CatalogApps.FirstOrDefaultAsync(a => a.Id == appId, cancellationToken)
            ?? throw new InvalidOperationException($"CatalogApp bulunamadı: {appId}");

        await ProbeAndPersistAsync(app, cancellationToken);
        return app;
    }

    public async Task CheckAllEnabledAsync(CancellationToken cancellationToken = default)
    {
        var apps = await db.CatalogApps
            .Where(a => a.IsEnabled && a.HealthUrl != null)
            .OrderBy(a => a.SortOrder)
            .ToListAsync(cancellationToken);

        foreach (var app in apps)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ProbeAndPersistAsync(app, cancellationToken);
        }
    }

    private async Task ProbeAndPersistAsync(CatalogApp app, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(app.HealthUrl))
        {
            app.RecordHealth(AppHealthStatus.Unknown, "HealthUrl tanımlı değil.");
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var client = httpClientFactory.CreateClient("nirengi-health");
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, app.HealthUrl);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if ((int)response.StatusCode is >= 200 and < 400)
            {
                app.RecordHealth(AppHealthStatus.Up);
            }
            else
            {
                app.RecordHealth(AppHealthStatus.Down, $"HTTP {(int)response.StatusCode}");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Sağlık kontrolü başarısız. App={Code}", app.Code);
            app.RecordHealth(AppHealthStatus.Down, Truncate(ex.Message, 500));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];
}
