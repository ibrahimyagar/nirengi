using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nirengi.Core.Entities;

namespace Nirengi.Infrastructure.Persistence.Configurations;

public sealed class SourceRunConfiguration : IEntityTypeConfiguration<SourceRun>
{
    public void Configure(EntityTypeBuilder<SourceRun> builder)
    {
        builder.ToTable("source_runs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Error).HasMaxLength(2000);
        builder.HasIndex(x => new { x.SourceId, x.StartedAt });
    }
}
