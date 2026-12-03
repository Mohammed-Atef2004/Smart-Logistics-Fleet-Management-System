using System.Text.Json;
using Application.Common.Ai;
using Domain.SharedKernel;
using Domain.Vehicles;
using Domain.Vehicles.Errors;
using Domain.Vehicles.ValueObjects;
using VehicleAggregate = Domain.Vehicles.Vehicle;

namespace Application.Features.Vehicle.Queries.MaintenanceForecast;

public sealed class GetMaintenanceForecastQueryHandler
    : IRequestHandler<GetMaintenanceForecastQuery, Result<MaintenanceForecastDto>>
{
    private static readonly TimeSpan FuelHistoryWindow = TimeSpan.FromDays(730);

    private readonly IVehicleRepository _vehicleRepository;
    private readonly IVehicleFuelReadingRepository _fuelReadingRepository;
    private readonly IAiService _aiService;

    public GetMaintenanceForecastQueryHandler(
        IVehicleRepository vehicleRepository,
        IVehicleFuelReadingRepository fuelReadingRepository,
        IAiService aiService)
    {
        _vehicleRepository = vehicleRepository;
        _fuelReadingRepository = fuelReadingRepository;
        _aiService = aiService;
    }

    public async Task<Result<MaintenanceForecastDto>> Handle(
        GetMaintenanceForecastQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var vehicles = await LoadVehiclesAsync(request.VehicleId, cancellationToken);

        if (vehicles.IsFailure)
            return Result<MaintenanceForecastDto>.Failure(vehicles.Error);

        var latestReadings = await LoadLatestReadingsAsync(
            request.VehicleId,
            now,
            cancellationToken);

        var forecasts = vehicles.Value
            .Select(vehicle => BuildForecast(vehicle, latestReadings, now))
            .ToList();

        var enrichment = await AiNarrative.EnrichAsync(
            _aiService,
            "Summarise the maintenance risk for this fleet and recommend the next action.",
            JsonSerializer.Serialize(new
            {
                generatedAt = now,
                vehicles = forecasts.Select(f => new
                {
                    f.VehicleId,
                    f.PlateNumber,
                    f.RiskScore,
                    f.RiskLevel,
                    f.PredictedMaintenanceDate,
                    f.Reasons
                })
            }),
            cancellationToken);

        return Result<MaintenanceForecastDto>.Success(new MaintenanceForecastDto(
            forecasts,
            now,
            enrichment.AiUsed,
            enrichment.Summary,
            enrichment.Recommendation));
    }

    private async Task<Result<List<VehicleAggregate>>> LoadVehiclesAsync(
        Guid? vehicleId,
        CancellationToken cancellationToken)
    {
        if (vehicleId is { } id)
        {
            var vehicle = await _vehicleRepository.GetByIdAsync(
                new VehicleId(id),
                cancellationToken);

            return vehicle is null
                ? Result<List<VehicleAggregate>>.Failure(VehicleErrors.NotFound(id))
                : Result<List<VehicleAggregate>>.Success([vehicle]);
        }

        var all = await _vehicleRepository.GetAllWithMaintenanceAsync(cancellationToken);
        return Result<List<VehicleAggregate>>.Success(all.ToList());
    }

    private async Task<IReadOnlyDictionary<Guid, VehicleFuelReading>> LoadLatestReadingsAsync(
        Guid? vehicleId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (vehicleId is { } id)
        {
            var latest = await _fuelReadingRepository.GetLatestAsync(id, cancellationToken);

            return latest is null
                ? new Dictionary<Guid, VehicleFuelReading>()
                : new Dictionary<Guid, VehicleFuelReading> { [id] = latest };
        }

        var readings = await _fuelReadingRepository.GetSinceAsync(
            now - FuelHistoryWindow,
            cancellationToken);

        return readings
            .GroupBy(r => r.VehicleId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(r => r.RecordedAt).First());
    }

    private static VehicleMaintenanceForecastDto BuildForecast(
        VehicleAggregate vehicle,
        IReadOnlyDictionary<Guid, VehicleFuelReading> latestReadings,
        DateTime now)
    {
        var lastCompleted = vehicle.MaintenanceSchedules
            .Where(m => m.IsCompleted && m.CompletedAt.HasValue)
            .MaxBy(m => m.CompletedAt)?.CompletedAt;

        var nextScheduled = vehicle.MaintenanceSchedules
            .Where(m => !m.IsCompleted)
            .OrderBy(m => m.ScheduledDate)
            .FirstOrDefault()?.ScheduledDate;

        latestReadings.TryGetValue(vehicle.Id.Value, out var latestReading);
        var odometer = latestReading?.OdometerReading ?? vehicle.FuelConsumption?.OdometerReading;

        var assessment = MaintenanceRiskCalculator.Assess(new MaintenanceRiskInput(
            now,
            lastCompleted,
            nextScheduled,
            odometer,
            vehicle.Status == Domain.Vehicles.Enums.VehicleStatus.InMaintenance));

        var referenceDate = lastCompleted ?? vehicle.CreatedAt;

        return new VehicleMaintenanceForecastDto(
            vehicle.Id.Value,
            vehicle.PlateNumber.Value,
            vehicle.Specification.Model,
            vehicle.Specification.Year,
            vehicle.Status.ToString(),
            odometer,
            lastCompleted,
            nextScheduled,
            Math.Max(0, (int)(now - referenceDate).TotalDays),
            assessment.RiskScore,
            assessment.RiskLevel,
            assessment.PredictedMaintenanceDateUtc,
            Recommendation(assessment.RiskLevel),
            assessment.Reasons);
    }

    private static string Recommendation(string riskLevel) => riskLevel switch
    {
        "Critical" => "Schedule maintenance immediately and avoid long-distance assignments until it is completed.",
        "High" => "Book maintenance within the next few days and prioritise this vehicle in the workshop queue.",
        "Medium" => "Book maintenance within the next two weeks and monitor the odometer and fuel trend.",
        _ => "No immediate action; keep the current maintenance schedule."
    };
}
