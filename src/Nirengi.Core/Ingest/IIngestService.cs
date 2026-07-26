using Nirengi.Core.Entities;

namespace Nirengi.Core.Ingest;

public interface IIngestService
{
    /// <summary>
    /// Kaynağı çeker, dataset/record upsert eder, SourceRun kaydı üretir.
    /// </summary>
    Task<SourceRun> SyncAsync(Guid sourceId, CancellationToken cancellationToken = default);
}
