using Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleFuelReadingConfiguration : IEntityTypeConfiguration<VehicleFuelReading>
{
    public void Configure(EntityTypeBuilder<VehicleFuelReading> builder)
    {
        builder.ToTable("VehicleFuelReadings");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.VehicleId).IsRequired();

        builder.Property(r => r.Liters)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(r => r.OdometerReading)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(r => r.DistanceSinceLastReadingKm).HasPrecision(18, 2);
        builder.Property(r => r.LitersPer100Km).HasPrecision(18, 2);

        builder.Property(r => r.RecordedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        // The anomaly scan reads one vehicle's history and the fleet-wide scan
        // reads a time window, so both access paths are indexed.
        builder.HasIndex(r => new { r.VehicleId, r.RecordedAt });
        builder.HasIndex(r => r.RecordedAt);

        // History rows do not participate in auditing or soft delete.
        builder.Ignore(r => r.CreatedAt);
        builder.Ignore(r => r.UpdatedAt);
        builder.Ignore(r => r.CreatedBy);
        builder.Ignore(r => r.UpdatedBy);
        builder.Ignore(r => r.IsDeleted);
        builder.Ignore(r => r.DeletedAtUtc);
    }
}
