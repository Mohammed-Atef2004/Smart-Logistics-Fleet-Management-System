using Application.Features.Users;
using Application.Features.Users.Services;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Entities;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    /// <summary>
    /// Writes authentication/profile audit records.
    ///
    /// Auditing is best-effort: the operation being audited has already
    /// succeeded (or already failed) by the time this runs, so a database
    /// hiccup while inserting the audit row must not turn a successful login or
    /// registration into a 500. Failures are logged and swallowed; caller
    /// cancellation is still honoured.
    /// </summary>
    public sealed class AuditService : IAuditService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<AuditService> _logger;

        public AuditService(AppDbContext db, ILogger<AuditService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task LogAsync(AuditEntry entry, CancellationToken ct = default)
        {
            try
            {
                // Create caps the free-text fields to the column sizes, so a
                // long provider error message cannot fail the insert.
                var log = AuditLog.Create(
                    actorId: entry.ActorId,
                    action: entry.Action,
                    entityType: entry.EntityType,
                    entityId: entry.EntityId,
                    ipAddress: entry.IpAddress,
                    succeeded: entry.Succeeded,
                    failureReason: entry.FailureReason,
                    occurredAt: entry.OccurredAtUtc);

                await _db.AuditLogs.AddAsync(log, ct);
                await _db.SaveChangesAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to persist audit entry {Action} for {EntityType}/{EntityId}.",
                    entry.Action,
                    entry.EntityType,
                    entry.EntityId);
            }
        }
    }
}
