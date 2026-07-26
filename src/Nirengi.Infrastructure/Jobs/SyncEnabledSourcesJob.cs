using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nirengi.Core.Ingest;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Jobs;

/// <summary>
/// Etkin tüm kaynakları sırayla senkronlar. Hangfire recurring job olarak çalışır.
/// </summary>
public sealed class SyncEnabledSourcesJob(
    IServiceScopeFactory scopeFactory,
    ILogger<SyncEnabledSourcesJob> logger)
{
    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NirengiDbContext>();
        var ingest = scope.ServiceProvider.GetRequiredService<IIngestService>();

        var sources = await db.Sources
            .Where(s => s.IsEnabled)
            .OrderBy(s => s.Code)
            .ToListAsync(cancellationToken);

        logger.LogInformation("Zamanlanmış sync başladı. Kaynak sayısı={Count}", sources.Count);

        foreach (var source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var run = await ingest.SyncAsync(source.Id, cancellationToken);
            logger.LogInformation(
                "Sync bitti. Source={Code} Status={Status} Upserted={Upserted} Skipped={Skipped}",
                source.Code, run.Status, run.ItemsUpserted, run.ItemsSkipped);
        }
    }
}
