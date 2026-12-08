using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Drivers;
using Domain.Drivers.Enums;
using Domain.Inventory;
using Domain.Invoices;
using Domain.Payments;
using Domain.Payments.Enums;
using Domain.Shifts;
using Domain.Shifts.Enums;
using Domain.Shipments;
using Domain.Shipments.Enums;
using Domain.Vehicles;
using Domain.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Dashboard.Queries.GetSummary;

/// <summary>
/// Aggregates the dashboard counters with SQL COUNT/SUM instead of loading
/// lists and counting them in memory. Repositories share one scoped
/// <c>DbContext</c>, so the queries run sequentially.
/// </summary>
public sealed class GetDashboardSummaryQueryHandler
    : IRequestHandler<GetDashboardSummaryQuery, Result<DashboardSummaryResponse>>
{
    private readonly IShipmentRepository _shipments;
    private readonly IDriverRepository _drivers;
    private readonly IShiftRepository _shifts;
    private readonly IVehicleRepository _vehicles;
    private readonly IWarehouseRepository _warehouses;
    private readonly IInventoryItemRepository _inventory;
    private readonly IInvoiceRepository _invoices;
    private readonly IClaimRepository _claims;
    private readonly IPaymentRepository _payments;

    public GetDashboardSummaryQueryHandler(
        IShipmentRepository shipments,
        IDriverRepository drivers,
        IShiftRepository shifts,
        IVehicleRepository vehicles,
        IWarehouseRepository warehouses,
        IInventoryItemRepository inventory,
        IInvoiceRepository invoices,
        IClaimRepository claims,
        IPaymentRepository payments)
    {
        _shipments = shipments;
        _drivers = drivers;
        _shifts = shifts;
        _vehicles = vehicles;
        _warehouses = warehouses;
        _inventory = inventory;
        _invoices = invoices;
        _claims = claims;
        _payments = payments;
    }

    public async Task<Result<DashboardSummaryResponse>> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var shipments = _shipments.EntityQuery;
        var totalShipments = await shipments.CountAsync(cancellationToken);
        var inTransitShipments = await shipments.CountAsync(
            shipment => shipment.Tracking.Status == ShipmentStatus.InTransit
                || shipment.Tracking.Status == ShipmentStatus.AtCustoms
                || shipment.Tracking.Status == ShipmentStatus.OutForDelivery
                || shipment.Tracking.Status == ShipmentStatus.ReadyForPickup,
            cancellationToken);
        var deliveredShipments = await shipments.CountAsync(
            shipment => shipment.Tracking.Status == ShipmentStatus.Delivered,
            cancellationToken);

        var drivers = _drivers.EntityQuery;
        var totalDrivers = await drivers.CountAsync(cancellationToken);
        var activeDrivers = await drivers.CountAsync(
            driver => driver.Status == DriverStatus.Active,
            cancellationToken);

        var activeShifts = await _shifts.EntityQuery.CountAsync(
            shift => shift.Status == ShiftStatus.Active,
            cancellationToken);

        var trackedVehicles = await _vehicles.EntityQuery.CountAsync(cancellationToken);

        var totalWarehouses = await _warehouses.EntityQuery.CountAsync(
            warehouse => warehouse.IsActive,
            cancellationToken);

        var inventory = _inventory.EntityQuery.Where(item => item.IsActive);
        var totalInventoryItems = await inventory.CountAsync(cancellationToken);
        var lowStockItems = await inventory.CountAsync(
            item => item.StockLevel.Quantity <= item.StockLevel.ReorderThreshold,
            cancellationToken);

        var totalInvoices = await _invoices.EntityQuery.CountAsync(cancellationToken);

        var pendingClaims = await _claims.EntityQuery.CountAsync(
            claim => claim.Status == ClaimStatus.Submitted
                || claim.Status == ClaimStatus.UnderReview,
            cancellationToken);

        var totalPaidAmount = await _payments.Query
            .Where(payment => payment.Status == PaymentStatus.Processed)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        var response = new DashboardSummaryResponse(
            totalShipments,
            inTransitShipments,
            deliveredShipments,
            totalDrivers,
            activeDrivers,
            activeShifts,
            trackedVehicles,
            totalWarehouses,
            totalInventoryItems,
            lowStockItems,
            totalInvoices,
            pendingClaims,
            totalPaidAmount);

        return Result<DashboardSummaryResponse>.Success(response);
    }
}
