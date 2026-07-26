using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nirengi.Core.Health;

namespace Nirengi.Infrastructure.Jobs;

/// <summary>
/// Katalog uygulamalarının HealthUrl'lerini kontrol eder.
/// </summary>
public sealed class CheckAppHealthJob(
    IServiceScopeFactory scopeFactory,
    ILogger<CheckAppHealthJob> logger)
{
    [AutomaticRetry(Attempts = 1)]
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IAppHealthChecker>();

        logger.LogInformation("Uygulama sağlık kontrolü başladı.");
        await checker.CheckAllEnabledAsync(cancellationToken);
        logger.LogInformation("Uygulama sağlık kontrolü bitti.");
    }
}
