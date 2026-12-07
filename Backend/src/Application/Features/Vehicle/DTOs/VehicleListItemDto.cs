namespace Application.Features.Vehicle.DTOs
{
    /// <summary>Row model for the fleet list screen.</summary>
    public sealed record VehicleListItemDto(
        Guid Id,
        string PlateNumber,
        string Status,
        string Model,
        int Year,
        string EngineType);
}
