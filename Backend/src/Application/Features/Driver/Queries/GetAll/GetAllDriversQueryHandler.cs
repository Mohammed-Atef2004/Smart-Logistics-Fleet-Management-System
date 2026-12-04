using Application.Features.Driver.DTOs;
using Domain.Drivers;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Driver.Queries.GetAll;

public sealed class GetAllDriversQueryHandler
    : IRequestHandler<GetAllDriversQuery, Result<PagedResult<DriverDto>>>
{
    private readonly IDriverRepository _driverRepository;
    private readonly IMapper _mapper;

    public GetAllDriversQueryHandler(IDriverRepository driverRepository, IMapper mapper)
    {
        _driverRepository = driverRepository;
        _mapper = mapper;
    }

    public async Task<Result<PagedResult<DriverDto>>> Handle(
        GetAllDriversQuery request,
        CancellationToken cancellationToken)
    {
        var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

        var query = _driverRepository.EntityQuery
            .OrderBy(d => d.FullName);

        var totalCount = await query.CountAsync(cancellationToken);

        var drivers = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<DriverDto>>.Success(new PagedResult<DriverDto>(
            _mapper.Map<List<DriverDto>>(drivers),
            page.PageNumber,
            page.PageSize,
            totalCount));
    }
}
