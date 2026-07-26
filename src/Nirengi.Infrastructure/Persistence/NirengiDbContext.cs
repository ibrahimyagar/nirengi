using Microsoft.EntityFrameworkCore;
using Nirengi.Core.Entities;

namespace Nirengi.Infrastructure.Persistence;

public sealed class NirengiDbContext(DbContextOptions<NirengiDbContext> options) : DbContext(options)
{
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<SourceRun> SourceRuns => Set<SourceRun>();
    public DbSet<Dataset> Datasets => Set<Dataset>();
    public DbSet<DataRecord> Records => Set<DataRecord>();
    public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();
    public DbSet<CatalogApp> CatalogApps => Set<CatalogApp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NirengiDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
