using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityAssets.Infrastructure.Data.Configurations;

public class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_WorkOrders_Status",
                "\"Status\" IN ('Open', 'Assigned', 'InProgress', 'Completed', 'Verified', 'Cancelled')");
            t.HasCheckConstraint("CK_WorkOrders_Priority",
                "\"Priority\" IN ('Low', 'Medium', 'High', 'Urgent')");
            t.HasCheckConstraint("CK_WorkOrders_ActualCost",
                "\"ActualCost\" IS NULL OR \"ActualCost\" >= 0");
            // From Assigned onwards the order must have a technician.
            t.HasCheckConstraint("CK_WorkOrders_AssignedWhenWorking",
                "\"Status\" IN ('Open', 'Cancelled') OR \"AssignedToId\" IS NOT NULL");
            // A completed (or verified) order must have an after photo and the actual cost (FR-19).
            t.HasCheckConstraint("CK_WorkOrders_CompletionData",
                "\"Status\" NOT IN ('Completed', 'Verified') OR " +
                "(\"AfterPhotoUrl\" IS NOT NULL AND \"ActualCost\" IS NOT NULL AND \"CompletedAt\" IS NOT NULL)");
        });

        builder.Property(w => w.Title).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Description).HasMaxLength(2000).IsRequired();
        builder.Property(w => w.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.AfterPhotoUrl).HasMaxLength(500);
        builder.Property(w => w.ReopenReason).HasMaxLength(1000);
        // ActualCost is decimal(18,2) through the convention in AppDbContext.

        // FR-17: only one open work order per asset at a time. A partial unique index
        // ignores Verified and Cancelled orders, so an asset keeps its full history.
        builder.HasIndex(w => w.AssetId)
            .IsUnique()
            .HasFilter("\"Status\" NOT IN ('Verified', 'Cancelled')")
            .HasDatabaseName("IX_WorkOrders_AssetId_OneOpen");

        builder.HasIndex(w => w.Status);
        builder.HasIndex(w => w.DueDate);

        builder.HasOne(w => w.Asset)
            .WithMany(a => a.WorkOrders)
            .HasForeignKey(w => w.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Optional one-to-one: Inspection -> WorkOrder. EF adds a unique index on InspectionId.
        builder.HasOne(w => w.Inspection)
            .WithOne(i => i.WorkOrder)
            .HasForeignKey<WorkOrder>(w => w.InspectionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Two relationships to User, so each one is named explicitly.
        builder.HasOne(w => w.AssignedTo)
            .WithMany(u => u.AssignedWorkOrders)
            .HasForeignKey(w => w.AssignedToId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(w => w.CreatedBy)
            .WithMany(u => u.CreatedWorkOrders)
            .HasForeignKey(w => w.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
