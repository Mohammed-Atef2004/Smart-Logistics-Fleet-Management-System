using Domain.SharedKernel;
using Domain.Vehicles.Enums;
using Domain.Vehicles.ValueObjects;

namespace Domain.Vehicles;

/// <summary>
/// Repository contract for the Vehicle aggregate.
/// Owned by the Domain (classic DDD); implemented by Infrastructure.
/// Inherits <see cref="IVehicleUniquenessChecker"/> (a Domain service used
/// by <see cref="Vehicle.Register"/> for plate-number uniqueness checks).
/// </summary>
public interface IVehicleRepository : IVehicleUniquenessChecker
{
    /// <summary>Deferred query root for read-side composition (no tracking).</summary>
    IQueryable<Vehicle> EntityQuery { get; }

    /// <summary>Get vehicle by its strongly-typed ID.</summary>
    Task<Vehicle?> GetByIdAsync(VehicleId id, CancellationToken cancellationToken = default);

    /// <summary>Get vehicle by plate number.</summary>
    Task<Vehicle?> GetByPlateNumberAsync(VehiclePlateNumber plateNumber, CancellationToken cancellationToken = default);

    /// <summary>Check if a vehicle with the given plate number exists.</summary>
    Task<bool> ExistsAsync(VehiclePlateNumber plateNumber, CancellationToken cancellationToken = default);

    /// <summary>Get all available vehicles (ready for assignment).</summary>
    Task<IReadOnlyList<Vehicle>> GetAvailableVehiclesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-side snapshot of every vehicle with its maintenance history.
    /// Used by the maintenance forecast, which needs the schedules but must
    /// not mutate anything.
    /// </summary>
    Task<IReadOnlyList<Vehicle>> GetAllWithMaintenanceAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Get vehicles by status.</summary>
    Task<IReadOnlyList<Vehicle>> GetByStatusAsync(VehicleStatus status, CancellationToken cancellationToken = default);

    /// <summary>Get vehicles due for maintenance on a specific date.</summary>
    Task<IReadOnlyList<Vehicle>> GetVehiclesDueForMaintenanceAsync(DateTime date, CancellationToken cancellationToken = default);

    /// <summary>Get vehicles with upcoming maintenance (within the next N days).</summary>
    Task<IReadOnlyList<Vehicle>> GetVehiclesWithUpcomingMaintenanceAsync(int daysAhead = 7, CancellationToken cancellationToken = default);

    /// <summary>Search vehicles by specification criteria (model, year, engine type).</summary>
    Task<IReadOnlyList<Vehicle>> SearchBySpecificationAsync(
        string? model = null,
        int? year = null,
        string? engineType = null,
        CancellationToken cancellationToken = default);

    /// <summary>Get a paginated list of vehicles.</summary>
    Task<(IReadOnlyList<Vehicle> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        VehicleStatus? status = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Vehicle entity);
}
