using Application.Common.Parsing;
using Domain.Inventory;
using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.ValueObjects;

namespace Application.Inventory.CreateInventoryItem
{
    public sealed class CreateInventoryItemCommandHandler
        : IRequestHandler<CreateInventoryItemCommand, Result<CreateInventoryItemResponse>>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IInventoryMovementRepository _movementRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateInventoryItemCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IInventoryMovementRepository movementRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _movementRepository = movementRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<CreateInventoryItemResponse>> Handle(
            CreateInventoryItemCommand command,
            CancellationToken cancellationToken)
        {
            // Validate and normalise the product info first so the duplicate
            // check compares the trimmed SKU the aggregate will actually store.
            var productInfoResult = ProductInfo.Create(command.Sku, command.Name, command.Description);
            if (productInfoResult.IsFailure)
                return Result<CreateInventoryItemResponse>.Failure(productInfoResult.Error);

            var productInfo = productInfoResult.Value;

            if (await _inventoryItemRepository.SkuExistsAsync(productInfo.Sku, cancellationToken))
                return Result<CreateInventoryItemResponse>.Failure(ProductInfoErrors.DuplicateSku);

            var stockLevelResult = StockLevel.Create(command.InitialQuantity, command.ReorderThreshold);
            if (stockLevelResult.IsFailure)
                return Result<CreateInventoryItemResponse>.Failure(stockLevelResult.Error);

            if (!WeightUnitParser.TryParse(command.WeightUnit, out var unit))
                return Result<CreateInventoryItemResponse>.Failure(WeightErrors.InvalidWeightUnit);

            var weightResult = Weight.Create(command.WeightValue, unit);
            if (weightResult.IsFailure)
                return Result<CreateInventoryItemResponse>.Failure(weightResult.Error);

            var itemId = InventoryItemId.New();

            var itemResult = InventoryItem.Create(
                itemId,
                productInfo,
                stockLevelResult.Value,
                weightResult.Value);

            if (itemResult.IsFailure)
                return Result<CreateInventoryItemResponse>.Failure(itemResult.Error);

            var item = itemResult.Value;

            await _inventoryItemRepository.AddAsync(item);

            // An opening balance is history too. Zero is a valid opening
            // quantity but not a movement, because movement units must be > 0.
            if (item.StockLevel.Quantity > 0)
            {
                var movementResult = InventoryMovement.Create(
                    item.Id.Value,
                    InventoryMovementType.InitialStock,
                    item.StockLevel.Quantity,
                    item.StockLevel.Quantity,
                    reason: "Initial stock");

                if (movementResult.IsFailure)
                    return Result<CreateInventoryItemResponse>.Failure(movementResult.Error);

                await _movementRepository.AddAsync(movementResult.Value, cancellationToken);
            }

            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result<CreateInventoryItemResponse>.Success(
                new CreateInventoryItemResponse(itemId.Value));
        }
    }
}
