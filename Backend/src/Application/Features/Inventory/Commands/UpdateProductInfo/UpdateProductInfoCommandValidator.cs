using Domain.Inventory.ValueObjects;

namespace Application.Inventory.UpdateProductInfo
{
    public sealed class UpdateProductInfoCommandValidator
        : AbstractValidator<UpdateProductInfoCommand>
    {
        public UpdateProductInfoCommandValidator()
        {
            RuleFor(x => x.InventoryItemId)
                .NotEmpty().WithMessage("Inventory item id is required.");

            RuleFor(x => x.Sku)
                .NotEmpty().WithMessage("SKU is required.")
                .MaximumLength(ProductInfo.MaxSkuLength)
                .WithMessage($"SKU cannot exceed {ProductInfo.MaxSkuLength} characters.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Product name is required.")
                .MaximumLength(ProductInfo.MaxNameLength)
                .WithMessage($"Product name cannot exceed {ProductInfo.MaxNameLength} characters.");

            RuleFor(x => x.Description)
                .MaximumLength(ProductInfo.MaxDescriptionLength)
                .WithMessage($"Product description cannot exceed {ProductInfo.MaxDescriptionLength} characters.");
        }
    }
}
