using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nirengi.Core.Entities;

namespace Nirengi.Infrastructure.Persistence.Configurations;

public sealed class CatalogAppConfiguration : IEntityTypeConfiguration<CatalogApp>
{
    public void Configure(EntityTypeBuilder<CatalogApp> builder)
    {
        builder.ToTable("catalog_apps");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Owner).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Url).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.HealthUrl).HasMaxLength(1000);
        builder.Property(x => x.LastError).HasMaxLength(1000);
        builder.Property(x => x.HealthStatus).HasConversion<string>().HasMaxLength(20);
    }
}
