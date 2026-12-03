using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;

namespace Application.Warehouses.CreateWarehouse
{
    public sealed class CreateWarehouseCommandHandler
        : IRequestHandler<CreateWarehouseCommand, Result<CreateWarehouseResponse>>
    {
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateWarehouseCommandHandler(
            IWarehouseRepository warehouseRepository,
            IUnitOfWork unitOfWork)
        {
            _warehouseRepository = warehouseRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<CreateWarehouseResponse>> Handle(
            CreateWarehouseCommand command,
            CancellationToken cancellationToken)
        {
            var addressResult = Address.Create(
                command.Street,
                command.City,
                command.Country,
                command.ZipCode);

            if (addressResult.IsFailure)
                return Result<CreateWarehouseResponse>.Failure(addressResult.Error);

            // The aggregate validates and trims the name; check uniqueness here
            // because it needs the repository.
            var normalizedName = command.Name?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result<CreateWarehouseResponse>.Failure(WarehouseErrors.EmptyName);

            if (await _warehouseRepository.NameExistsAsync(normalizedName, cancellationToken))
                return Result<CreateWarehouseResponse>.Failure(WarehouseErrors.DuplicateName);

            var warehouseId = WarehouseId.New();

            var warehouseResult = Warehouse.Create(warehouseId, normalizedName, addressResult.Value);
            if (warehouseResult.IsFailure)
                return Result<CreateWarehouseResponse>.Failure(warehouseResult.Error);

            await _warehouseRepository.AddAsync(warehouseResult.Value);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result<CreateWarehouseResponse>.Success(
                new CreateWarehouseResponse(warehouseId.Id));
        }
    }
}
