using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;

namespace Application.Warehouses.UnassignItemFromLocation
{
    public sealed class UnassignItemFromLocationCommandHandler
        : IRequestHandler<UnassignItemFromLocationCommand, Result>
    {
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IUnitOfWork _unitOfWork;

        public UnassignItemFromLocationCommandHandler(
            IWarehouseRepository warehouseRepository,
            IInventoryItemRepository inventoryItemRepository,
            IUnitOfWork unitOfWork)
        {
            _warehouseRepository = warehouseRepository;
            _inventoryItemRepository = inventoryItemRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(
            UnassignItemFromLocationCommand command,
            CancellationToken cancellationToken)
        {
            var warehouseId = WarehouseId.From(command.WarehouseId);
            var locationId = StorageLocationId.From(command.StorageLocationId);
            var itemId = InventoryItemId.From(command.InventoryItemId);

            var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId, cancellationToken);
            if (warehouse is null)
                return Result.Failure(WarehouseErrors.NotFound);

            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            // The item must actually be stored at the given location; otherwise
            // unassigning from the wrong warehouse/location would corrupt both
            // sides of the cross-aggregate reference.
            if (item.WarehouseId is null
                || item.WarehouseId != warehouseId
                || item.StorageLocationId != locationId)
                return Result.Failure(InventoryErrors.NotAssignedToLocation);

            var warehouseResult = warehouse.UnassignItemFromLocation(locationId, itemId);
            if (warehouseResult.IsFailure)
                return warehouseResult;

            var itemResult = item.UnassignFromLocation();
            if (itemResult.IsFailure)
                return itemResult;

            _warehouseRepository.Update(warehouse);
            _inventoryItemRepository.Update(item);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
