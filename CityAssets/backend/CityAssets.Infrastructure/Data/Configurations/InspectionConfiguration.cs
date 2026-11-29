using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

public class InspectionConfiguration : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Inspections_ConditionRating", "\"ConditionRating\" BETWEEN 1 AND 5");
            // FR-15: a photo is required when the rating is 2 or below.
            t.HasCheckConstraint("CK_Inspections_PhotoWhenDamaged",
                "\"ConditionRating\" > 2 OR \"PhotoUrl\" IS NOT NULL");
        });

        builder.Property(i => i.Notes).HasMaxLength(2000);
        builder.Property(i => i.PhotoUrl).HasMaxLength(500);

        // Inspection history on the asset page, newest first (FR-13).
        builder.HasIndex(i => new { i.AssetId, i.InspectedAt });

        // Inspections are history: deleting an asset or a user must not delete them.
        builder.HasOne(i => i.Asset)
            .WithMany(a => a.Inspections)
            .HasForeignKey(i => i.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Inspector)
            .WithMany(u => u.Inspections)
            .HasForeignKey(i => i.InspectorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
