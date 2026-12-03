using System.Text.Json;
using Application.Common.Ai;
using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Inventory.Queries.DemandForecast;

public sealed class ForecastInventoryDemandQueryHandler
    : IRequestHandler<ForecastInventoryDemandQuery, Result<InventoryDemandForecastDto>>
{
    private const int DefaultLeadTimeDays = 14;

    private readonly IInventoryItemRepository _itemRepository;
    private readonly IInventoryMovementRepository _movementRepository;
    private readonly IAiService _aiService;

    public ForecastInventoryDemandQueryHandler(
        IInventoryItemRepository itemRepository,
        IInventoryMovementRepository movementRepository,
        IAiService aiService)
    {
        _itemRepository = itemRepository;
        _movementRepository = movementRepository;
        _aiService = aiService;
    }

    public async Task<Result<InventoryDemandForecastDto>> Handle(
        ForecastInventoryDemandQuery request,
        CancellationToken cancellationToken)
    {
        var lookbackDays = Math.Clamp(request.LookbackDays, 7, 365);
        var horizonDays = Math.Clamp(request.HorizonDays, 7, 180);
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-lookbackDays);

        var items = await LoadItemsAsync(request.InventoryItemId, cancellationToken);
        if (items.IsFailure)
            return Result<InventoryDemandForecastDto>.Failure(items.Error);

        var movements = await LoadMovementsAsync(
            request.InventoryItemId,
            cutoff,
            cancellationToken);

        var movementsByItem = movements
            .GroupBy(m => m.InventoryItemId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var forecasts = items.Value
            .Select(item =>
            {
                var outflow = movementsByItem.GetValueOrDefault(item.Id.Value, [])
                    .Where(m => m.Type == Domain.Inventory.Enums.InventoryMovementType.StockRemoved)
                    .Sum(m => m.Units);

                var result = DemandForecastCalculator.Calculate(new DemandForecastInput(
                    item.StockLevel.Quantity,
                    item.StockLevel.ReorderThreshold,
                    outflow,
                    lookbackDays,
                    horizonDays,
                    DefaultLeadTimeDays));

                return new InventoryDemandForecastItemDto(
                    item.Id.Value,
                    item.ProductInfo.Sku,
                    item.ProductInfo.Name,
                    item.StockLevel.Quantity,
                    item.StockLevel.ReorderThreshold,
                    outflow,
                    result.AverageDailyDemand,
                    result.ForecastUnits,
                    result.SuggestedReorderPoint,
                    result.RecommendedOrderQuantity,
                    result.DaysUntilStockOut,
                    result.RiskLevel,
                    Recommendation(result.RiskLevel, result.RecommendedOrderQuantity),
                    result.Reasons);
            })
            .OrderByDescending(item => item.RiskLevel == "Critical")
            .ThenByDescending(item => item.RiskLevel == "High")
            .ThenByDescending(item => item.RecommendedOrderQuantity)
            .ToList();

        var enrichment = await AiNarrative.EnrichAsync(
            _aiService,
            "Summarise the inventory demand forecast and recommend the most urgent replenishment.",
            JsonSerializer.Serialize(new
            {
                generatedAt = now,
                lookbackDays,
                horizonDays,
                items = forecasts
            }),
            cancellationToken);

        return Result<InventoryDemandForecastDto>.Success(new InventoryDemandForecastDto(
            forecasts,
            lookbackDays,
            horizonDays,
            now,
            enrichment.AiUsed,
            enrichment.Summary,
            enrichment.Recommendation));
    }

    private async Task<Result<List<InventoryItem>>> LoadItemsAsync(
        Guid? itemId,
        CancellationToken cancellationToken)
    {
        if (itemId is { } id)
        {
            var item = await _itemRepository.GetByIdAsync(
                InventoryItemId.From(id),
                cancellationToken);

            return item is null
                ? Result<List<InventoryItem>>.Failure(InventoryErrors.NotFound)
                : Result<List<InventoryItem>>.Success([item]);
        }

        var items = await _itemRepository.EntityQuery
            .Where(i => i.IsActive)
            .OrderBy(i => i.ProductInfo.Sku)
            .ToListAsync(cancellationToken);

        return Result<List<InventoryItem>>.Success(items);
    }

    private async Task<IReadOnlyList<InventoryMovement>> LoadMovementsAsync(
        Guid? itemId,
        DateTime cutoff,
        CancellationToken cancellationToken)
    {
        return itemId is { } id
            ? await _movementRepository.GetForItemAsync(id, cutoff, cancellationToken)
            : await _movementRepository.GetSinceAsync(cutoff, cancellationToken);
    }

    private static string Recommendation(string riskLevel, int recommendedOrder) => riskLevel switch
    {
        "Critical" => $"Reorder immediately ({recommendedOrder} units) to avoid a stock-out.",
        "High" => $"Place a replenishment order soon ({recommendedOrder} units).",
        "Medium" => $"Plan a replenishment order within the next few weeks ({recommendedOrder} units).",
        _ => "No replenishment needed right now."
    };
}
