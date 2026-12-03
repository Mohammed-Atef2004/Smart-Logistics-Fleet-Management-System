using Domain.Warehouse;

namespace Application.Warehouses.AddStorageLocation
{
    public sealed class AddStorageLocationCommandValidator : AbstractValidator<AddStorageLocationCommand>
    {
        public AddStorageLocationCommandValidator()
        {
            RuleFor(x => x.WarehouseId)
                .NotEmpty().WithMessage("Warehouse id is required.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Storage location name is required.")
                .MaximumLength(StorageLocation.MaxNameLength)
                .WithMessage($"Storage location name cannot exceed {StorageLocation.MaxNameLength} characters.");

            RuleFor(x => x.MaxSlots)
                .GreaterThan(0).WithMessage("Max slots must be greater than zero.");
        }
    }
}
