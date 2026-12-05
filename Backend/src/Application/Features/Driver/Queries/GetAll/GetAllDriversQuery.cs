using Application.Features.Driver.DTOs;

namespace Application.Features.Driver.Queries.GetAll;

public sealed record GetAllDriversQuery(int PageNumber = 1, int PageSize = 20)
    : IRequest<Result<PagedResult<DriverDto>>>;
