using System;

namespace Infrastructure.Persistence.Entities
{
    /// <summary>
    /// Infrastructure entity - not a domain entity. It is written exclusively
    /// through <c>IAuditService</c>.
    ///
    /// <see cref="Create"/> normalises and caps the free-text fields to the
    /// configured column sizes, so an oversized error message or a blank action
    /// can never turn an authentication attempt into a 500.
    /// </summary>
    public sealed class AuditLog
    {
        public const int MaxActionLength = 100;
        public const int MaxEntityTypeLength = 100;
        public const int MaxIpAddressLength = 45;   // IPv6 max length
        public const int MaxFailureReasonLength = 500;

        private const string UnknownValue = "Unknown";

        public long Id { get; private set; }  // auto-increment
        public Guid ActorId { get; private set; }  // Who Did The Action
        public string Action { get; private set; } = default!;  // what is the action
        public string EntityType { get; private set; } = default!;  // on what action
        public Guid EntityId { get; private set; }  // ID
        public string? IpAddress { get; private set; }  // from where
        public bool Succeeded { get; private set; }
        public string? FailureReason { get; private set; }
        public DateTime OccurredAt { get; private set; }

        private AuditLog() { }  // EF Core constructor

        public static AuditLog Create(
            Guid actorId,
            string? action,
            string? entityType,
            Guid entityId,
            string? ipAddress,
            bool succeeded,
            string? failureReason = null,
            DateTime? occurredAt = null) => new()
            {
                ActorId = actorId,
                Action = NormalizeRequired(action, MaxActionLength),
                EntityType = NormalizeRequired(entityType, MaxEntityTypeLength),
                EntityId = entityId,
                IpAddress = NormalizeOptional(ipAddress, MaxIpAddressLength),
                Succeeded = succeeded,
                FailureReason = NormalizeOptional(failureReason, MaxFailureReasonLength),
                OccurredAt = occurredAt ?? DateTime.UtcNow
            };

        private static string NormalizeRequired(string? value, int maxLength)
        {
            var normalized = value?.Trim();

            if (string.IsNullOrEmpty(normalized))
                return UnknownValue;

            return normalized.Length > maxLength
                ? normalized[..maxLength]
                : normalized;
        }

        private static string? NormalizeOptional(string? value, int maxLength)
        {
            var normalized = value?.Trim();

            if (string.IsNullOrEmpty(normalized))
                return null;

            return normalized.Length > maxLength
                ? normalized[..maxLength]
                : normalized;
        }
    }
}
