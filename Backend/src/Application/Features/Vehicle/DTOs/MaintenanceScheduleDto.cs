namespace Application.Features.Vehicle.DTOs
{
    /// <summary>Read model for one maintenance schedule on a vehicle.</summary>
    public sealed record MaintenanceScheduleDto(
        Guid Id,
        string Description,
        DateTime ScheduledDate,
        bool IsCompleted,
        DateTime? CompletedAt,
        string? Remarks);
}
