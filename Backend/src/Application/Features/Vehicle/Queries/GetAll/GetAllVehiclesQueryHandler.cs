using Application.Features.Vehicle.DTOs;
using Domain.SharedKernel;
using Domain.Vehicles;
using Domain.Vehicles.Enums;
using Domain.Vehicles.Errors;

namespace Application.Features.Vehicle.Queries.GetAll;

public sealed class GetAllVehiclesQueryHandler
    : IRequestHandler<GetAllVehiclesQuery, Result<PagedResult<VehicleListItemDto>>>
{
    private readonly IVehicleRepository _vehicleRepository;

    public GetAllVehiclesQueryHandler(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task<Result<PagedResult<VehicleListItemDto>>> Handle(
        GetAllVehiclesQuery request,
        CancellationToken cancellationToken)
    {
        var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

        VehicleStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status)
            && !request.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<VehicleStatus>(request.Status, ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed))
            {
                return Result<PagedResult<VehicleListItemDto>>.Failure(
                    VehicleErrors.InvalidStatus(request.Status));
            }

            status = parsed;
        }

        var (items, totalCount) = await _vehicleRepository.GetPagedAsync(
            page.PageNumber,
            page.PageSize,
            status,
            cancellationToken);

        var dtos = items
            .Select(v => new VehicleListItemDto(
                v.Id.Value,
                v.PlateNumber.Value,
                v.Status.ToString(),
                v.Specification.Model,
                v.Specification.Year,
                v.Specification.EngineType))
            .ToList();

        return Result<PagedResult<VehicleListItemDto>>.Success(new PagedResult<VehicleListItemDto>(
            dtos,
            page.PageNumber,
            page.PageSize,
            totalCount));
    }
}
