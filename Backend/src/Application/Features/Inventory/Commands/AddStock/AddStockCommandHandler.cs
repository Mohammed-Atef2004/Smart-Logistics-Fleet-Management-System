using Domain.Inventory;
using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;

namespace Application.Inventory.AddStock
{
    public sealed class AddStockCommandHandler : IRequestHandler<AddStockCommand, Result>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IInventoryMovementRepository _movementRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AddStockCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IInventoryMovementRepository movementRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _movementRepository = movementRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(AddStockCommand command, CancellationToken cancellationToken)
        {
            var itemId = InventoryItemId.From(command.InventoryItemId);

            // Write flow: the generic EntityQuery is AsNoTracking, so changes
            // made through it would never be persisted. Use the tracked read.
            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            var result = item.AddStock(command.Units);
            if (result.IsFailure)
                return result;

            // The aggregate snapshot and its history row commit together.
            var movementResult = InventoryMovement.Create(
                item.Id.Value,
                InventoryMovementType.StockAdded,
                command.Units,
                item.StockLevel.Quantity);

            if (movementResult.IsFailure)
                return Result.Failure(movementResult.Error);

            _inventoryItemRepository.Update(item);
            await _movementRepository.AddAsync(movementResult.Value, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
