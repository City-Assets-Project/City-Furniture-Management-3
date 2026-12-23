using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable(t =>
        {
            // Brief section 4: rules the database must protect.
            t.HasCheckConstraint("CK_Assets_Latitude", "\"Latitude\" BETWEEN -90 AND 90");
            t.HasCheckConstraint("CK_Assets_Longitude", "\"Longitude\" BETWEEN -180 AND 180");
            t.HasCheckConstraint("CK_Assets_ConditionRating",
                "\"ConditionRating\" IS NULL OR \"ConditionRating\" BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Assets_Status",
                "\"Status\" IN ('Active', 'UnderMaintenance', 'Removed')");
        });

        builder.Property(a => a.Code).HasMaxLength(20).IsRequired();
        builder.Property(a => a.Street).HasMaxLength(200).IsRequired();
        builder.Property(a => a.PhotoUrl).HasMaxLength(500);

        // Saved as text ("Active") instead of a number, so the data is readable in pgAdmin.
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        // Asset.Code is unique.
        builder.HasIndex(a => a.Code).IsUnique();

        // Used by the list filters and the map bounding-box query (FR-11, FR-12).
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => new { a.Latitude, a.Longitude });

        builder.HasOne(a => a.AssetType)
            .WithMany(t => t.Assets)
            .HasForeignKey(a => a.AssetTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.District)
            .WithMany(d => d.Assets)
            .HasForeignKey(a => a.DistrictId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
