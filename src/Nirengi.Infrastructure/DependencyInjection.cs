using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nirengi.Core.Connectors;
using Nirengi.Core.Enums;
using Nirengi.Core.Ingest;
using Nirengi.Infrastructure.Connectors;
using Nirengi.Infrastructure.Ingest;
using Nirengi.Infrastructure.Jobs;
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
        services.AddTransient<SyncEnabledSourcesJob>();

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

        services.AddHangfireServer(options =>
        {
            options.WorkerCount = 1;
            options.SchedulePollingInterval = TimeSpan.FromSeconds(30);
        });

        return services;
    }

    public static void MapNirengiHangfire(this IApplicationBuilder app, IConfiguration configuration)
    {
        var enabled = configuration.GetValue("Nirengi:HangfireDashboard", true);
        if (!enabled)
            return;

        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = [new AllowAllDashboardAuthorizationFilter()],
            DashboardTitle = "Nirengi Jobs (demo)"
        });

        var cron = configuration["Nirengi:SyncCron"] ?? Cron.Hourly();
        RecurringJob.AddOrUpdate<SyncEnabledSourcesJob>(
            "sync-enabled-sources",
            job => job.ExecuteAsync(CancellationToken.None),
            cron);
    }
}

/// <summary>
/// Demo için açık dashboard. Production'da auth eklenmeli — bilinçli geçici tercih.
/// </summary>
public sealed class AllowAllDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context) => true;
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
