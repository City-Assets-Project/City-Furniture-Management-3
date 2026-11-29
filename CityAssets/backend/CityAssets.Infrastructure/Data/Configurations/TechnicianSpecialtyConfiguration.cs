using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

/// <summary>Many-to-many: Technician (User) and AssetType (FR-09).</summary>
public class TechnicianSpecialtyConfiguration : IEntityTypeConfiguration<TechnicianSpecialty>
{
    public void Configure(EntityTypeBuilder<TechnicianSpecialty> builder)
    {
        // Composite key: a technician has each asset type at most once.
        builder.HasKey(s => new { s.TechnicianId, s.AssetTypeId });

        builder.HasOne(s => s.Technician)
            .WithMany(u => u.Specialties)
            .HasForeignKey(s => s.TechnicianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.AssetType)
            .WithMany(t => t.TechnicianSpecialties)
            .HasForeignKey(s => s.AssetTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
