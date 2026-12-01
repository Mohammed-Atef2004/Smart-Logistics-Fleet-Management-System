using Domain.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace Application.Warehouses.GetAllWarehouses
{
    public sealed class GetAllWarehousesQueryHandler
        : IRequestHandler<GetAllWarehousesQuery, Result<IReadOnlyList<GetAllWarehousesResponse>>>
    {
        private readonly IWarehouseRepository _readRepository;

        public GetAllWarehousesQueryHandler(IWarehouseRepository readRepository)
            => _readRepository = readRepository;

        public async Task<Result<IReadOnlyList<GetAllWarehousesResponse>>> Handle(
            GetAllWarehousesQuery query,
            CancellationToken cancellationToken)
        {
            var warehousesQuery = _readRepository.EntityQuery;

            // activeOnly=false must return every warehouse, not only the
            // deactivated ones.
            if (query.ActiveOnly)
                warehousesQuery = warehousesQuery.Where(w => w.IsActive);

            var warehouses = await warehousesQuery
                .OrderBy(w => w.Name)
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

            return Result<IReadOnlyList<GetAllWarehousesResponse>>.Success(response);
        }
    }
}
