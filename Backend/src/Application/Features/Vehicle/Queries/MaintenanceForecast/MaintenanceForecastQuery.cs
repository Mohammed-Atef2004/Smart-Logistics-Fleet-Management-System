namespace Application.Features.Vehicle.Queries.MaintenanceForecast;

/// <summary>
/// Fleet maintenance forecast. When <paramref name="VehicleId"/> is supplied
/// only that vehicle is assessed; otherwise every vehicle is returned.
/// </summary>
public sealed record GetMaintenanceForecastQuery(Guid? VehicleId = null)
    : IRequest<Result<MaintenanceForecastDto>>;

public sealed record MaintenanceForecastDto(
    IReadOnlyList<VehicleMaintenanceForecastDto> Vehicles,
    DateTime GeneratedAt,
    bool AiUsed,
    string? Summary,
    string? Recommendation);

public sealed record VehicleMaintenanceForecastDto(
    Guid VehicleId,
    string PlateNumber,
    string Model,
    int Year,
    string Status,
    decimal? OdometerReading,
    DateTime? LastCompletedMaintenanceAt,
    DateTime? NextScheduledMaintenanceAt,
    int DaysSinceLastMaintenance,
    int RiskScore,
    string RiskLevel,
    DateTime PredictedMaintenanceDate,
    string Recommendation,
    IReadOnlyList<string> Reasons);
