using System.Text.Json;
using Application.Common.Ai;
using Domain.SharedKernel;
using Domain.Vehicles;
using Domain.Vehicles.Errors;
using Domain.Vehicles.ValueObjects;
using VehicleAggregate = Domain.Vehicles.Vehicle;

namespace Application.Features.Vehicle.Queries.FuelAnomalies;

public sealed class DetectFuelAnomaliesQueryHandler
    : IRequestHandler<DetectFuelAnomaliesQuery, Result<FuelAnomalyReportDto>>
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IVehicleFuelReadingRepository _fuelReadingRepository;
    private readonly IAiService _aiService;

    public DetectFuelAnomaliesQueryHandler(
        IVehicleRepository vehicleRepository,
        IVehicleFuelReadingRepository fuelReadingRepository,
        IAiService aiService)
    {
        _vehicleRepository = vehicleRepository;
        _fuelReadingRepository = fuelReadingRepository;
        _aiService = aiService;
    }

    public async Task<Result<FuelAnomalyReportDto>> Handle(
        DetectFuelAnomaliesQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var lookbackDays = Math.Clamp(request.LookbackDays, 7, 365);
        var cutoff = now.AddDays(-lookbackDays);

        var load = await LoadAsync(request.VehicleId, cutoff, cancellationToken);
        if (load.IsFailure)
            return Result<FuelAnomalyReportDto>.Failure(load.Error);

        var (vehicles, readings) = load.Value;
        var plateById = vehicles.ToDictionary(v => v.Id.Value, v => v.PlateNumber.Value);

        var anomalies = new List<FuelAnomalyDto>();
        var analyzed = 0;
        var insufficient = 0;

        foreach (var group in readings.GroupBy(r => r.VehicleId))
        {
            analyzed++;

            var detection = FuelAnomalyDetector.Detect(group.ToList());

            if (detection is null)
            {
                insufficient++;
                continue;
            }

            anomalies.Add(new FuelAnomalyDto(
                group.Key,
                plateById.GetValueOrDefault(group.Key, "unknown"),
                detection.Latest.RecordedAt,
                detection.Latest.Liters,
                detection.Latest.OdometerReading,
                detection.Latest.LitersPer100Km!.Value,
                detection.BaselineLitersPer100Km,
                detection.DeviationPercent,
                detection.StandardDeviations,
                detection.Severity,
                detection.Reasons));
        }

        var ordered = anomalies
            .OrderByDescending(a => a.Severity == "High")
            .ThenByDescending(a => a.DeviationPercent)
            .ToList();

        var enrichment = await AiNarrative.EnrichAsync(
            _aiService,
            "Explain the fuel anomalies and recommend an operational follow-up.",
            JsonSerializer.Serialize(new
            {
                generatedAt = now,
                lookbackDays,
                anomalies = ordered
            }),
            cancellationToken);

        return Result<FuelAnomalyReportDto>.Success(new FuelAnomalyReportDto(
            ordered,
            analyzed,
            insufficient,
            now,
            enrichment.AiUsed,
            enrichment.Summary,
            enrichment.Recommendation));
    }

    private async Task<Result<(List<VehicleAggregate> Vehicles, List<VehicleFuelReading> Readings)>> LoadAsync(
        Guid? vehicleId,
        DateTime cutoff,
        CancellationToken cancellationToken)
    {
        if (vehicleId is { } id)
        {
            var vehicle = await _vehicleRepository.GetByIdAsync(
                new VehicleId(id),
                cancellationToken);

            if (vehicle is null)
                return Result<(List<VehicleAggregate>, List<VehicleFuelReading>)>
                    .Failure(VehicleErrors.NotFound(id));

            var recent = await _fuelReadingRepository.GetRecentAsync(id, 100, cancellationToken);

            return Result<(List<VehicleAggregate>, List<VehicleFuelReading>)>.Success((
                [vehicle],
                recent.Where(r => r.RecordedAt >= cutoff).ToList()));
        }

        var vehicles = await _vehicleRepository.GetAllWithMaintenanceAsync(cancellationToken);
        var readings = await _fuelReadingRepository.GetSinceAsync(cutoff, cancellationToken);

        return Result<(List<VehicleAggregate>, List<VehicleFuelReading>)>.Success((
            vehicles.ToList(),
            readings.ToList()));
    }
}
