using Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Type)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(message => message.Content)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(message => message.OccurredOnUtc)
            .IsRequired();

        builder.Property(message => message.ProcessedOnUtc);

        builder.Property(message => message.Error)
            .HasMaxLength(2000);

        builder.Property(message => message.RetryCount)
            .IsRequired();

        builder.Property(message => message.NextAttemptOnUtc)
            .IsRequired();

        // The worker scans pending messages ordered by creation time. A filtered
        // index keeps that scan cheap as the table grows.
        builder.HasIndex(message => new { message.ProcessedOnUtc, message.NextAttemptOnUtc })
            .HasDatabaseName("IX_OutboxMessages_Pending");
    }
}
