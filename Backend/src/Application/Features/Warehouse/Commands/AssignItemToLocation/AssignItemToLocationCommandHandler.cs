using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;

namespace Application.Warehouses.AssignItemToLocation
{
    public sealed class AssignItemToLocationCommandHandler
        : IRequestHandler<AssignItemToLocationCommand, Result>
    {
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AssignItemToLocationCommandHandler(
            IWarehouseRepository warehouseRepository,
            IInventoryItemRepository inventoryItemRepository,
            IUnitOfWork unitOfWork)
        {
            _warehouseRepository = warehouseRepository;
            _inventoryItemRepository = inventoryItemRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(
            AssignItemToLocationCommand command,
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

            // Guard both aggregates before mutating either one, so a rejected
            // assignment leaves no partially changed entity behind.
            if (!item.IsActive)
                return Result.Failure(InventoryErrors.Inactive);

            if (item.WarehouseId is not null)
                return Result.Failure(InventoryErrors.AlreadyAssignedToLocation);

            var warehouseResult = warehouse.AssignItemToLocation(locationId, itemId);
            if (warehouseResult.IsFailure)
                return warehouseResult;

            var itemResult = item.AssignToLocation(warehouseId, locationId);
            if (itemResult.IsFailure)
                return itemResult;

            _warehouseRepository.Update(warehouse);
            _inventoryItemRepository.Update(item);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
