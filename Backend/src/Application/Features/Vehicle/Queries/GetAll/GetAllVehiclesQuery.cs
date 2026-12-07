using Application.Features.Vehicle.DTOs;

namespace Application.Features.Vehicle.Queries.GetAll;

public sealed record GetAllVehiclesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Status = null)
    : IRequest<Result<PagedResult<VehicleListItemDto>>>;
