using Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.ToTable("InventoryMovements");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.InventoryItemId).IsRequired();

        builder.Property(m => m.Type)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(m => m.Units).IsRequired();
        builder.Property(m => m.ResultingQuantity).IsRequired();

        builder.Property(m => m.Reason)
            .HasMaxLength(InventoryMovement.MaxReasonLength)
            .IsRequired(false);

        builder.Property(m => m.OccurredAt)
            .HasColumnType("datetime2")
            .IsRequired();

        // Demand forecasting reads one item's outflow over a window, so both
        // the per-item and fleet-wide access paths are indexed.
        builder.HasIndex(m => new { m.InventoryItemId, m.OccurredAt });
        builder.HasIndex(m => m.OccurredAt);

        // History rows do not participate in auditing or soft delete.
        builder.Ignore(m => m.CreatedAt);
        builder.Ignore(m => m.UpdatedAt);
        builder.Ignore(m => m.CreatedBy);
        builder.Ignore(m => m.UpdatedBy);
        builder.Ignore(m => m.IsDeleted);
        builder.Ignore(m => m.DeletedAtUtc);
    }
}
