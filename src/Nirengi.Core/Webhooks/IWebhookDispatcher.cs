using Nirengi.Core.Entities;

namespace Nirengi.Core.Webhooks;

public interface IWebhookDispatcher
{
    /// <summary>
    /// Etkin webhook abonelerine sync.completed olayını HMAC imzalı POST eder.
    /// Hatalar yutulur (ingest'i bozmaz); loglanır.
    /// </summary>
    Task DispatchSyncCompletedAsync(Source source, SourceRun run, CancellationToken cancellationToken = default);
}
