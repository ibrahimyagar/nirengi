using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nirengi.Core.Entities;

namespace Nirengi.Infrastructure.Persistence.Configurations;

public sealed class DataRecordConfiguration : IEntityTypeConfiguration<DataRecord>
{
    public void Configure(EntityTypeBuilder<DataRecord> builder)
    {
        builder.ToTable("records");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExternalId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(2000);
        builder.Property(x => x.Category).HasMaxLength(100);
        builder.Property(x => x.PayloadJson).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.ContentHash).HasMaxLength(64).IsRequired();

        builder.HasIndex(x => new { x.DatasetId, x.ExternalId }).IsUnique();
        builder.HasIndex(x => x.ContentHash);
        builder.HasIndex(x => x.Category);
        builder.HasIndex(x => x.OccurredAt);

        builder.HasOne(x => x.Neighborhood)
            .WithMany(x => x.Records)
            .HasForeignKey(x => x.NeighborhoodId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
