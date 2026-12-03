using Application.Common.Ai;

namespace Application.Features.Inventory.Queries.DemandForecast;

public sealed record DemandForecastInput(
    int CurrentQuantity,
    int ReorderThreshold,
    int OutflowUnits,
    int LookbackDays,
    int HorizonDays,
    int LeadTimeDays = 14);

public sealed record DemandForecastResult(
    decimal AverageDailyDemand,
    int ForecastUnits,
    int SuggestedReorderPoint,
    int RecommendedOrderQuantity,
    int? DaysUntilStockOut,
    string RiskLevel,
    IReadOnlyList<string> Reasons);

/// <summary>
/// Simple, explainable demand model: average daily outflow from the lookback
/// window, projected over the horizon, plus one week of safety stock and the
/// lead-time demand. No history means no demand signal, not zero demand.
/// </summary>
public static class DemandForecastCalculator
{
    private const int SafetyStockDays = 7;

    public static DemandForecastResult Calculate(DemandForecastInput input)
    {
        var lookbackDays = Math.Max(1, input.LookbackDays);
        var horizonDays = Math.Max(1, input.HorizonDays);
        var leadTimeDays = Math.Max(0, input.LeadTimeDays);

        var averageDailyDemand = (decimal)input.OutflowUnits / lookbackDays;
        var forecastUnits = (int)Math.Ceiling(averageDailyDemand * horizonDays);
        var safetyStock = (int)Math.Ceiling(averageDailyDemand * SafetyStockDays);
        var leadTimeDemand = (int)Math.Ceiling(averageDailyDemand * leadTimeDays);
        var reorderPoint = leadTimeDemand + safetyStock;

        var recommendedOrder = Math.Max(
            0,
            forecastUnits + reorderPoint - input.CurrentQuantity);

        int? daysUntilStockOut = averageDailyDemand > 0
            ? (int)Math.Floor(input.CurrentQuantity / averageDailyDemand)
            : null;

        var riskLevel = DetermineRisk(
            input.CurrentQuantity,
            input.ReorderThreshold,
            daysUntilStockOut);

        var reasons = new List<string>();

        if (input.OutflowUnits == 0)
        {
            reasons.Add("No stock outflow was recorded in the lookback window.");
        }
        else
        {
            reasons.Add($"Average daily outflow is {averageDailyDemand:0.00} units over {lookbackDays} days.");
            reasons.Add($"Projected demand for the next {horizonDays} days is {forecastUnits} units.");
        }

        if (daysUntilStockOut is { } days)
            reasons.Add($"Current quantity covers approximately {days} day(s) at the current outflow.");
        else if (input.CurrentQuantity > 0)
            reasons.Add("No outflow trend is available to estimate coverage.");

        if (input.CurrentQuantity <= input.ReorderThreshold)
            reasons.Add($"Quantity ({input.CurrentQuantity}) is at or below the reorder threshold ({input.ReorderThreshold}).");

        if (recommendedOrder > 0)
            reasons.Add($"Suggested order quantity is {recommendedOrder} units.");

        if (reasons.Count == 0)
            reasons.Add("Stock coverage is healthy against the current demand.");

        return new DemandForecastResult(
            Math.Round(averageDailyDemand, 2),
            forecastUnits,
            reorderPoint,
            recommendedOrder,
            daysUntilStockOut,
            riskLevel,
            reasons);
    }

    private static string DetermineRisk(
        int currentQuantity,
        int reorderThreshold,
        int? daysUntilStockOut)
    {
        if (currentQuantity == 0)
            return "Critical";

        if (daysUntilStockOut is { } days)
        {
            if (days <= 7)
                return "Critical";

            if (days <= 14)
                return "High";

            if (days <= 30)
                return "Medium";
        }

        return currentQuantity <= reorderThreshold ? "High" : "Low";
    }
}
