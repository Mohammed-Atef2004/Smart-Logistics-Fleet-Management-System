using Domain.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace Application.Warehouses.GetAllWarehouses
{
    public sealed class GetAllWarehousesQueryHandler
        : IRequestHandler<GetAllWarehousesQuery, Result<PagedResult<GetAllWarehousesResponse>>>
    {
        private readonly IWarehouseRepository _readRepository;

        public GetAllWarehousesQueryHandler(IWarehouseRepository readRepository)
            => _readRepository = readRepository;

        public async Task<Result<PagedResult<GetAllWarehousesResponse>>> Handle(
            GetAllWarehousesQuery query,
            CancellationToken cancellationToken)
        {
            var page = PaginationRequest.Create(query.PageNumber, query.PageSize);

            var warehousesQuery = _readRepository.EntityQuery;

            // activeOnly=false must return every warehouse, not only the
            // deactivated ones.
            if (query.ActiveOnly)
                warehousesQuery = warehousesQuery.Where(w => w.IsActive);

            warehousesQuery = warehousesQuery.OrderBy(w => w.Name);

            var totalCount = await warehousesQuery.CountAsync(cancellationToken);

            var warehouses = await warehousesQuery
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);

            var response = warehouses
                .Select(w => new GetAllWarehousesResponse(
                    w.Id,
                    w.Name,
                    w.IsActive,
                    w.Address.City,
                    w.Address.Country,
                    w.StorageLocations.Count))
                .ToList();

            return Result<PagedResult<GetAllWarehousesResponse>>.Success(
                new PagedResult<GetAllWarehousesResponse>(
                    response,
                    page.PageNumber,
                    page.PageSize,
                    totalCount));
        }
    }
}
