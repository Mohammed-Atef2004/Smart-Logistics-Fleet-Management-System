using Domain.Inventory;
using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;

namespace Application.Inventory.RemoveStock
{
    public sealed class RemoveStockCommandHandler : IRequestHandler<RemoveStockCommand, Result>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IInventoryMovementRepository _movementRepository;
        private readonly IUnitOfWork _unitOfWork;

        public RemoveStockCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IInventoryMovementRepository movementRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _movementRepository = movementRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(RemoveStockCommand command, CancellationToken cancellationToken)
        {
            var itemId = InventoryItemId.From(command.InventoryItemId);

            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            var result = item.RemoveStock(command.Units);
            if (result.IsFailure)
                return result;

            // Outflow is what demand forecasting consumes, so every removal is
            // recorded with the resulting snapshot.
            var movementResult = InventoryMovement.Create(
                item.Id.Value,
                InventoryMovementType.StockRemoved,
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
