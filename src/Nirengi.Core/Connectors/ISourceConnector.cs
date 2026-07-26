using Nirengi.Core.Entities;
using Nirengi.Core.Enums;

namespace Nirengi.Core.Connectors;

/// <summary>
/// Dış kaynaktan veri çeken konnektör sözleşmesi.
/// Yeni kaynak tipi = yeni implementasyon + DI kaydı. Core değişmez.
/// </summary>
public interface ISourceConnector
{
    SourceType Type { get; }

    Task<ConnectorFetchResult> FetchAsync(Source source, CancellationToken cancellationToken = default);
}
