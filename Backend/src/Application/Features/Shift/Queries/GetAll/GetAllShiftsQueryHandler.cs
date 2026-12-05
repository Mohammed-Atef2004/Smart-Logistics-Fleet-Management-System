using Application.Features.Shift.DTOs;
using Domain.Drivers.ValueObjects;
using Domain.Shifts;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Shift.Queries.GetAll;

public sealed class GetAllShiftsQueryHandler
    : IRequestHandler<GetAllShiftsQuery, Result<PagedResult<ShiftDto>>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IMapper _mapper;

    public GetAllShiftsQueryHandler(IShiftRepository shiftRepository, IMapper mapper)
    {
        _shiftRepository = shiftRepository;
        _mapper = mapper;
    }

    public async Task<Result<PagedResult<ShiftDto>>> Handle(
        GetAllShiftsQuery request,
        CancellationToken cancellationToken)
    {
        var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

        var query = _shiftRepository.EntityQuery;

        if (request.DriverId is { } driverId)
        {
            var driver = new DriverId(driverId);
            query = query.Where(s => s.DriverId == driver);
        }

        if (request.Status is { } status)
            query = query.Where(s => s.Status == status);

        query = query.OrderBy(s => s.ShiftStart);

        var totalCount = await query.CountAsync(cancellationToken);

        var shifts = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<ShiftDto>>.Success(new PagedResult<ShiftDto>(
            _mapper.Map<List<ShiftDto>>(shifts),
            page.PageNumber,
            page.PageSize,
            totalCount));
    }
}
