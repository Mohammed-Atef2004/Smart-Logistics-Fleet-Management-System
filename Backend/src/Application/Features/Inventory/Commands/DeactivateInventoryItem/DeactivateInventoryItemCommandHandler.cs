using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;

namespace Application.Inventory.DeactivateInventoryItem
{
    public sealed class DeactivateInventoryItemCommandHandler
        : IRequestHandler<DeactivateInventoryItemCommand, Result>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IUnitOfWork _unitOfWork;

        public DeactivateInventoryItemCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(
            DeactivateInventoryItemCommand command,
            CancellationToken cancellationToken)
        {
            var itemId = InventoryItemId.From(command.InventoryItemId);

            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            var result = item.Deactivate();
            if (result.IsFailure)
                return result;

            _inventoryItemRepository.Update(item);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
