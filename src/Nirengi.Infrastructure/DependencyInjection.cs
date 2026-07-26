using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nirengi.Core.Connectors;
using Nirengi.Core.Enums;
using Nirengi.Core.Ingest;
using Nirengi.Infrastructure.Connectors;
using Nirengi.Infrastructure.Ingest;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Nirengi")
            ?? throw new InvalidOperationException("Connection string 'Nirengi' bulunamadı.");

        services.AddDbContext<NirengiDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddHttpClient<CkanConnector>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Nirengi/0.1 (+independent-demo; open-data-only)");
        });

        services.AddTransient<ISourceConnector>(sp => sp.GetRequiredService<CkanConnector>());
        services.AddTransient<IConnectorResolver, ConnectorResolver>();
        services.AddScoped<IIngestService, IngestService>();

        return services;
    }
}

public interface IConnectorResolver
{
    ISourceConnector Resolve(SourceType type);
}

public sealed class ConnectorResolver(IEnumerable<ISourceConnector> connectors) : IConnectorResolver
{
    public ISourceConnector Resolve(SourceType type)
    {
        var connector = connectors.FirstOrDefault(c => c.Type == type);
        return connector
            ?? throw new InvalidOperationException($"'{type}' için kayıtlı konnektör yok.");
    }
}
