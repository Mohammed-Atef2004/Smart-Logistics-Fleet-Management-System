namespace Application.Features.Dashboard.Queries.GetSummary;

/// <summary>
/// Fleet-wide counters for the dashboard stat cards. All values are computed
/// from the full data set, so they stay correct once a list outgrows one page.
/// </summary>
public sealed record DashboardSummaryResponse(
    int TotalShipments,
    int InTransitShipments,
    int DeliveredShipments,
    int TotalDrivers,
    int ActiveDrivers,
    int ActiveShifts,
    int TrackedVehicles,
    int TotalWarehouses,
    int TotalInventoryItems,
    int LowStockItems,
    int TotalInvoices,
    int PendingClaims,
    decimal TotalPaidAmount);
