using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

public class AssetTypeConfiguration : IEntityTypeConfiguration<AssetType>
{
    public void Configure(EntityTypeBuilder<AssetType> builder)
    {
        builder.ToTable(t =>
            // 2 to 5 upper-case letters, so codes look like BEN-000123.
            t.HasCheckConstraint("CK_AssetTypes_Prefix", "\"Prefix\" ~ '^[A-Z]{2,5}$'"));

        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.Prefix).HasMaxLength(5).IsRequired();
        builder.Property(t => t.IconName).HasMaxLength(50).IsRequired();

        builder.HasIndex(t => t.Name).IsUnique();
        builder.HasIndex(t => t.Prefix).IsUnique();
    }
}
