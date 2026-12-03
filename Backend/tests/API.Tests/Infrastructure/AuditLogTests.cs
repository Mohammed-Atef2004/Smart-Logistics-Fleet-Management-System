using FluentAssertions;
using Infrastructure.Persistence.Entities;

namespace API.Tests.Infrastructure;

/// <summary>
/// The audit write path is fed by authentication handlers, so it must be
/// impossible for caller-supplied text to violate the configured column
/// lengths or leave required text empty.
/// </summary>
public class AuditLogTests
{
    [Fact]
    public void Create_Should_TrimAndKeepValidValues()
    {
        var occurredAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        var log = AuditLog.Create(
            Guid.NewGuid(),
            "  User.Login  ",
            "  User  ",
            Guid.NewGuid(),
            "  127.0.0.1  ",
            succeeded: true,
            failureReason: "  none  ",
            occurredAt: occurredAt);

        log.Action.Should().Be("User.Login");
        log.EntityType.Should().Be("User");
        log.IpAddress.Should().Be("127.0.0.1");
        log.FailureReason.Should().Be("none");
        log.OccurredAt.Should().Be(occurredAt);
    }

    [Fact]
    public void Create_Should_FallbackToUnknown_ForBlankRequiredText()
    {
        var log = AuditLog.Create(
            Guid.NewGuid(), "   ", null, Guid.NewGuid(), null, succeeded: false);

        log.Action.Should().Be("Unknown");
        log.EntityType.Should().Be("Unknown");
        log.IpAddress.Should().BeNull();
        log.FailureReason.Should().BeNull();
    }

    [Fact]
    public void Create_Should_CapTextToColumnLengths()
    {
        var log = AuditLog.Create(
            Guid.NewGuid(),
            new string('A', AuditLog.MaxActionLength + 50),
            new string('E', AuditLog.MaxEntityTypeLength + 50),
            Guid.NewGuid(),
            new string('i', AuditLog.MaxIpAddressLength + 50),
            succeeded: false,
            failureReason: new string('R', AuditLog.MaxFailureReasonLength + 50));

        log.Action.Should().HaveLength(AuditLog.MaxActionLength);
        log.EntityType.Should().HaveLength(AuditLog.MaxEntityTypeLength);
        log.IpAddress.Should().HaveLength(AuditLog.MaxIpAddressLength);
        log.FailureReason.Should().HaveLength(AuditLog.MaxFailureReasonLength);
    }

    [Fact]
    public void Create_Should_DefaultOccurredAt_ToUtcNow()
    {
        var before = DateTime.UtcNow;

        var log = AuditLog.Create(
            Guid.NewGuid(), "User.Login", "User", Guid.NewGuid(), null, succeeded: true);

        log.OccurredAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
    }
}
