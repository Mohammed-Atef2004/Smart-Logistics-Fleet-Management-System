using Domain.Warehouse;
using Domain.Warehouse.ValueObjects;

namespace Application.Warehouses.CreateWarehouse
{
    public sealed class CreateWarehouseCommandValidator : AbstractValidator<CreateWarehouseCommand>
    {
        public CreateWarehouseCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Warehouse name is required.")
                .MaximumLength(Warehouse.MaxNameLength)
                .WithMessage($"Warehouse name cannot exceed {Warehouse.MaxNameLength} characters.");

            RuleFor(x => x.Street)
                .NotEmpty().WithMessage("Street is required.")
                .MaximumLength(Address.MaxStreetLength)
                .WithMessage($"Street cannot exceed {Address.MaxStreetLength} characters.");

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required.")
                .MaximumLength(Address.MaxCityLength)
                .WithMessage($"City cannot exceed {Address.MaxCityLength} characters.");

            RuleFor(x => x.Country)
                .NotEmpty().WithMessage("Country is required.")
                .MaximumLength(Address.MaxCountryLength)
                .WithMessage($"Country cannot exceed {Address.MaxCountryLength} characters.");

            RuleFor(x => x.ZipCode)
                .NotEmpty().WithMessage("Zip code is required.")
                .MaximumLength(Address.MaxZipCodeLength)
                .WithMessage($"Zip code cannot exceed {Address.MaxZipCodeLength} characters.");
        }
    }
}
