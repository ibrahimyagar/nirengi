using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nirengi.Core.Connectors;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Core.Hashing;
using Nirengi.Core.Ingest;
using Nirengi.Core.Webhooks;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Ingest;

/// <summary>
/// Konnektör çıktısını kanonik modele yazar.
/// Aynı (DatasetId, ExternalId) + aynı ContentHash → skip (idempotent).
/// </summary>
public sealed class IngestService(
    NirengiDbContext db,
    IConnectorResolver connectorResolver,
    IWebhookDispatcher webhooks,
    ILogger<IngestService> logger) : IIngestService
{
    public async Task<SourceRun> SyncAsync(Guid sourceId, CancellationToken cancellationToken = default)
    {
        var source = await db.Sources
            .FirstOrDefaultAsync(s => s.Id == sourceId, cancellationToken)
            ?? throw new InvalidOperationException($"Source bulunamadı: {sourceId}");

        if (!source.IsEnabled)
            throw new InvalidOperationException($"Source kapalı: {source.Code}");

        var run = SourceRun.Start(source.Id);
        db.SourceRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            var connector = connectorResolver.Resolve(source.Type);
            var fetch = await connector.FetchAsync(source, cancellationToken);

            var fetched = 0;
            var upserted = 0;
            var skipped = 0;

            foreach (var normalizedDataset in fetch.Datasets)
            {
                var dataset = await UpsertDatasetAsync(source.Id, normalizedDataset, cancellationToken);

                foreach (var item in normalizedDataset.Items)
                {
                    fetched++;
                    var changed = await UpsertItemAsync(dataset.Id, item, cancellationToken);
                    if (changed)
                        upserted++;
                    else
                        skipped++;
                }
            }

            run.Complete(fetched, upserted, skipped);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Sync tamamlandı. Source={Code} Fetched={Fetched} Upserted={Upserted} Skipped={Skipped}",
                source.Code, fetched, upserted, skipped);

            if (run.Status == SourceRunStatus.Succeeded)
                await webhooks.DispatchSyncCompletedAsync(source, run, cancellationToken);

            return run;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sync başarısız. Source={Code}", source.Code);
            run.Fail(ex.Message);
            await db.SaveChangesAsync(cancellationToken);
            return run;
        }
    }

    private async Task<Dataset> UpsertDatasetAsync(
        Guid sourceId,
        NormalizedDataset normalized,
        CancellationToken cancellationToken)
    {
        var dataset = await db.Datasets
            .FirstOrDefaultAsync(d => d.Code == normalized.Code, cancellationToken);

        if (dataset is null)
        {
            dataset = Dataset.Create(
                sourceId,
                normalized.Code,
                normalized.Title,
                normalized.Description,
                normalized.Category,
                normalized.License);
            db.Datasets.Add(dataset);
        }
        else
        {
            dataset.Touch(normalized.Title, normalized.Description, normalized.Category);
        }

        await db.SaveChangesAsync(cancellationToken);
        return dataset;
    }

    private async Task<bool> UpsertItemAsync(
        Guid datasetId,
        NormalizedItem item,
        CancellationToken cancellationToken)
    {
        var hash = ContentHasher.Compute(item.PayloadJson);
        var neighborhoodId = await ResolveNeighborhoodIdAsync(item.NeighborhoodCode, cancellationToken);

        var existing = await db.Records.FirstOrDefaultAsync(
            r => r.DatasetId == datasetId && r.ExternalId == item.ExternalId,
            cancellationToken);

        if (existing is null)
        {
            db.Records.Add(DataRecord.Create(
                datasetId,
                item.ExternalId,
                item.Title,
                item.PayloadJson,
                hash,
                item.Summary,
                item.Category,
                item.OccurredAt,
                neighborhoodId,
                item.Latitude,
                item.Longitude));
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }

        var changed = existing.ApplyIncoming(
            item.Title,
            item.PayloadJson,
            hash,
            item.Summary,
            item.Category,
            item.OccurredAt,
            neighborhoodId,
            item.Latitude,
            item.Longitude);

        await db.SaveChangesAsync(cancellationToken);
        return changed;
    }

    private async Task<Guid?> ResolveNeighborhoodIdAsync(
        string? neighborhoodCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(neighborhoodCode))
            return null;

        var code = neighborhoodCode.Trim().ToLowerInvariant();
        var neighborhood = await db.Neighborhoods
            .FirstOrDefaultAsync(n => n.Code == code, cancellationToken);
        return neighborhood?.Id;
    }
}
