namespace Application.Features.Vehicle.Queries.FuelAnomalies;

/// <summary>
/// Detects vehicles whose latest fuel consumption is materially above their
/// own recent baseline. When <paramref name="VehicleId"/> is supplied only that
/// vehicle is analysed.
/// </summary>
public sealed record DetectFuelAnomaliesQuery(Guid? VehicleId = null, int LookbackDays = 90)
    : IRequest<Result<FuelAnomalyReportDto>>;

public sealed record FuelAnomalyReportDto(
    IReadOnlyList<FuelAnomalyDto> Anomalies,
    int VehiclesAnalyzed,
    int VehiclesWithInsufficientHistory,
    DateTime GeneratedAt,
    bool AiUsed,
    string? Summary,
    string? Recommendation);

public sealed record FuelAnomalyDto(
    Guid VehicleId,
    string PlateNumber,
    DateTime ReadingAt,
    decimal Liters,
    decimal OdometerReading,
    decimal LitersPer100Km,
    decimal BaselineLitersPer100Km,
    decimal DeviationPercent,
    decimal StandardDeviations,
    string Severity,
    IReadOnlyList<string> Reasons);
