using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;

namespace Application.Inventory.UpdateProductInfo
{
    public sealed class UpdateProductInfoCommandHandler
        : IRequestHandler<UpdateProductInfoCommand, Result>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateProductInfoCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(
            UpdateProductInfoCommand command,
            CancellationToken cancellationToken)
        {
            var itemId = InventoryItemId.From(command.InventoryItemId);

            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            var productInfoResult = ProductInfo.Create(command.Sku, command.Name, command.Description);
            if (productInfoResult.IsFailure)
                return Result.Failure(productInfoResult.Error);

            var productInfo = productInfoResult.Value;

            // Only check uniqueness when the SKU actually changes; otherwise the
            // item would collide with itself.
            if (!string.Equals(item.ProductInfo.Sku, productInfo.Sku, StringComparison.OrdinalIgnoreCase)
                && await _inventoryItemRepository.SkuExistsAsync(productInfo.Sku, cancellationToken))
                return Result.Failure(ProductInfoErrors.DuplicateSku);

            var result = item.UpdateProductInfo(productInfo);
            if (result.IsFailure)
                return result;

            _inventoryItemRepository.Update(item);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
