using Application.Common.Parsing;
using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.ValueObjects;

namespace Application.Inventory.UpdateWeight
{
    public sealed class UpdateWeightCommandHandler : IRequestHandler<UpdateWeightCommand, Result>
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateWeightCommandHandler(
            IInventoryItemRepository inventoryItemRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> Handle(UpdateWeightCommand command, CancellationToken cancellationToken)
        {
            var itemId = InventoryItemId.From(command.InventoryItemId);

            var item = await _inventoryItemRepository.GetByIdAsync(itemId, cancellationToken);
            if (item is null)
                return Result.Failure(InventoryErrors.NotFound);

            // Enum.Parse used to throw (500) for unknown units. Parse safely and
            // reject undefined members instead of accepting numeric strings.
            if (!WeightUnitParser.TryParse(command.WeightUnit, out var unit))
                return Result.Failure(WeightErrors.InvalidWeightUnit);

            var weightResult = Weight.Create(command.WeightValue, unit);
            if (weightResult.IsFailure)
                return Result.Failure(weightResult.Error);

            var result = item.UpdateWeight(weightResult.Value);
            if (result.IsFailure)
                return result;

            _inventoryItemRepository.Update(item);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
