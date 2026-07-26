using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nirengi.Core.Entities;

namespace Nirengi.Infrastructure.Persistence.Configurations;

public sealed class DatasetConfiguration : IEntityTypeConfiguration<Dataset>
{
    public void Configure(EntityTypeBuilder<Dataset> builder)
    {
        builder.ToTable("datasets");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();

        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Category).HasMaxLength(100);
        builder.Property(x => x.License).HasMaxLength(100);

        builder.HasMany(x => x.Records)
            .WithOne(x => x.Dataset)
            .HasForeignKey(x => x.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
