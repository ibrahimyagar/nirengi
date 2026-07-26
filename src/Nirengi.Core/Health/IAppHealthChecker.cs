using Nirengi.Core.Entities;

namespace Nirengi.Core.Health;

public interface IAppHealthChecker
{
    Task<CatalogApp> CheckAsync(Guid appId, CancellationToken cancellationToken = default);

    Task CheckAllEnabledAsync(CancellationToken cancellationToken = default);
}
