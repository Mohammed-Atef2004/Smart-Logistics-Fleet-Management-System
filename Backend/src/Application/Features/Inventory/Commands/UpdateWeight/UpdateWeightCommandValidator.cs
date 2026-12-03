using Application.Common.Parsing;

namespace Application.Inventory.UpdateWeight
{
    public sealed class UpdateWeightCommandValidator : AbstractValidator<UpdateWeightCommand>
    {
        public UpdateWeightCommandValidator()
        {
            RuleFor(x => x.InventoryItemId)
                .NotEmpty().WithMessage("Inventory item id is required.");

            RuleFor(x => x.WeightValue)
                .GreaterThan(0).WithMessage("Weight value must be greater than zero.");

            RuleFor(x => x.WeightUnit)
                .NotEmpty()
                .Must(u => WeightUnitParser.TryParse(u, out _))
                .WithMessage("Invalid weight unit. Valid values: Kg, Gram, Pound.");
        }
    }
}
