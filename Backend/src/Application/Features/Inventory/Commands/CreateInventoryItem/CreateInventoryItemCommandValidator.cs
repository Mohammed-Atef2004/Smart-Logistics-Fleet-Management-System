using Application.Common.Parsing;
using Domain.Inventory.ValueObjects;

namespace Application.Inventory.CreateInventoryItem
{
    public sealed class CreateInventoryItemCommandValidator
        : AbstractValidator<CreateInventoryItemCommand>
    {
        public CreateInventoryItemCommandValidator()
        {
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

            RuleFor(x => x.InitialQuantity)
                .GreaterThanOrEqualTo(0).WithMessage("Initial quantity cannot be negative.");

            RuleFor(x => x.ReorderThreshold)
                .GreaterThanOrEqualTo(0).WithMessage("Reorder threshold cannot be negative.");

            RuleFor(x => x.WeightValue)
                .GreaterThan(0).WithMessage("Weight value must be greater than zero.");

            RuleFor(x => x.WeightUnit)
                .NotEmpty()
                .Must(u => WeightUnitParser.TryParse(u, out _))
                .WithMessage("Invalid weight unit. Valid values: Kg, Gram, Pound.");
        }
    }
}
