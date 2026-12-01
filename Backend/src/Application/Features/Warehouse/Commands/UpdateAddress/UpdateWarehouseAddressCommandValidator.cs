using Domain.Warehouse.ValueObjects;

namespace Application.Warehouses.UpdateAddress
{
    public sealed class UpdateWarehouseAddressCommandValidator
        : AbstractValidator<UpdateWarehouseAddressCommand>
    {
        public UpdateWarehouseAddressCommandValidator()
        {
            RuleFor(x => x.WarehouseId)
                .NotEmpty().WithMessage("Warehouse id is required.");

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
