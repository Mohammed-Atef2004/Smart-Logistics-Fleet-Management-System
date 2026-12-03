namespace Application.Features.Inventory.Queries.DemandForecast;

/// <summary>
/// Projects demand from the append-only stock movement history and suggests a
/// reorder point and order quantity.
/// </summary>
public sealed record ForecastInventoryDemandQuery(
    Guid? InventoryItemId = null,
    int LookbackDays = 90,
    int HorizonDays = 30)
    : IRequest<Result<InventoryDemandForecastDto>>;

public sealed record InventoryDemandForecastDto(
    IReadOnlyList<InventoryDemandForecastItemDto> Items,
    int LookbackDays,
    int HorizonDays,
    DateTime GeneratedAt,
    bool AiUsed,
    string? Summary,
    string? Recommendation);

public sealed record InventoryDemandForecastItemDto(
    Guid InventoryItemId,
    string Sku,
    string ProductName,
    int CurrentQuantity,
    int ReorderThreshold,
    int OutflowUnits,
    decimal AverageDailyDemand,
    int ForecastUnits,
    int SuggestedReorderPoint,
    int RecommendedOrderQuantity,
    int? DaysUntilStockOut,
    string RiskLevel,
    string Recommendation,
    IReadOnlyList<string> Reasons);
