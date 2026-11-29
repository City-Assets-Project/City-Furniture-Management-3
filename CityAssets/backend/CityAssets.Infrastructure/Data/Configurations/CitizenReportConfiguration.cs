using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

public class CitizenReportConfiguration : IEntityTypeConfiguration<CitizenReport>
{
    public void Configure(EntityTypeBuilder<CitizenReport> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_CitizenReports_Latitude", "\"Latitude\" BETWEEN -90 AND 90");
            t.HasCheckConstraint("CK_CitizenReports_Longitude", "\"Longitude\" BETWEEN -180 AND 180");
            t.HasCheckConstraint("CK_CitizenReports_Status", "\"Status\" IN ('New', 'Converted', 'Dismissed')");
        });

        builder.Property(c => c.Description).HasMaxLength(1000).IsRequired();
        builder.Property(c => c.PhotoUrl).HasMaxLength(500);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.SubmitterIp).HasMaxLength(45); // long enough for IPv6

        builder.HasIndex(c => c.Status);
        // Rate limit query: reports from this IP in the last hour.
        builder.HasIndex(c => new { c.SubmitterIp, c.CreatedAt });

        builder.HasOne(c => c.Asset)
            .WithMany()
            .HasForeignKey(c => c.AssetId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(c => c.WorkOrder)
            .WithMany()
            .HasForeignKey(c => c.WorkOrderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
