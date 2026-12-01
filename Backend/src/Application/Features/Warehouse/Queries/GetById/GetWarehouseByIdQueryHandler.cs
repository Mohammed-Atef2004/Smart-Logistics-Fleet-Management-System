using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Microsoft.EntityFrameworkCore;

namespace Application.Warehouses.GetWarehouseById
{
    public sealed class GetWarehouseByIdQueryHandler
        : IRequestHandler<GetWarehouseByIdQuery, Result<GetWarehouseByIdResponse>>
    {
        private readonly IWarehouseRepository _readRepository;

        public GetWarehouseByIdQueryHandler(IWarehouseRepository readRepository)
            => _readRepository = readRepository;

        public async Task<Result<GetWarehouseByIdResponse>> Handle(
            GetWarehouseByIdQuery query,
            CancellationToken cancellationToken)
        {
            var warehouse = await _readRepository.EntityQuery
                .FirstOrDefaultAsync(w => w.Id == query.Id, cancellationToken);

            if (warehouse is null)
                return Result<GetWarehouseByIdResponse>.Failure(WarehouseErrors.NotFound);

            var response = new GetWarehouseByIdResponse(
                warehouse.Id,
                warehouse.Name,
                warehouse.IsActive,
                warehouse.Address.Street,
                warehouse.Address.City,
                warehouse.Address.Country,
                warehouse.Address.ZipCode,
                warehouse.StorageLocations
                    .Select(sl => new StorageLocationResponse(
                        sl.Id,
                        sl.Name,
                        sl.IsActive,
                        sl.Capacity.MaxSlots,
                        sl.Capacity.UsedSlots,
                        sl.Capacity.AvailableSlots,
                        sl.AssignedItems.ToList()))
                    .ToList());

            return Result<GetWarehouseByIdResponse>.Success(response);
        }
    }
}
