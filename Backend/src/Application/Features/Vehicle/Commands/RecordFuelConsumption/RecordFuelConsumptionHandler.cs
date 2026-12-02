using Domain.Vehicles;
using Domain.Vehicles.Errors;
using Domain.Vehicles.ValueObjects;

namespace Application.Features.Vehicle.Commands.RecordFuelConsumption;

public sealed class RecordFuelConsumptionCommandHandler : IRequestHandler<RecordFuelConsumptionCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IVehicleFuelReadingRepository _fuelReadingRepository;

    public RecordFuelConsumptionCommandHandler(
        IUnitOfWork unitOfWork,
        IVehicleRepository vehicleRepository,
        IVehicleFuelReadingRepository fuelReadingRepository)
    {
        _unitOfWork = unitOfWork;
        _vehicleRepository = vehicleRepository;
        _fuelReadingRepository = fuelReadingRepository;
    }

    public async Task<Result> Handle(RecordFuelConsumptionCommand request, CancellationToken cancellationToken)
    {
        var vehicle = await _vehicleRepository.GetByIdAsync(new VehicleId(request.VehicleId), cancellationToken);

        if (vehicle is null)
            return Result.Failure(VehicleErrors.NotFound(request.VehicleId));

        var fuelResult = FuelConsumption.Create(request.Liters, request.OdometerReading);
        if (fuelResult.IsFailure)
            return Result.Failure(fuelResult.Error);

        // Compute the delta against the previous reading before mutating the
        // aggregate, so a rolled-back odometer fails without leaving state
        // behind (and without appending a bogus history row).
        var previousReading = await _fuelReadingRepository.GetLatestAsync(
            request.VehicleId,
            cancellationToken);

        var readingResult = VehicleFuelReading.Create(
            request.VehicleId,
            request.Liters,
            request.OdometerReading,
            previousReading?.OdometerReading);

        if (readingResult.IsFailure)
            return Result.Failure(readingResult.Error);

        var result = vehicle.RecordFuelConsumption(fuelResult.Value);

        if (result.IsFailure)
            return result;

        // The history row and the latest-reading snapshot commit together.
        await _fuelReadingRepository.AddAsync(readingResult.Value, cancellationToken);
        await _unitOfWork.CompleteAsync(cancellationToken);

        return Result.Success();
    }
}
