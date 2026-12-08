using Application.Features.Dashboard.Queries.GetSummary;
using Application.Tests.Fakes;
using Domain.Claims;
using Domain.Claims.ValueObjects;
using Domain.Drivers.Enums;
using Domain.Drivers.ValueObjects;
using Domain.Inventory;
using Domain.Inventory.ValueObjects;
using Domain.Invoices;
using Domain.Payments;
using Domain.Shipments.Enums;
using Domain.Shipments.ValueObjects;
using Domain.Shifts;
using Domain.Vehicles;
using Domain.Vehicles.ValueObjects;
using Domain.Warehouse;
using Domain.Warehouse.ValueObjects;
using FluentAssertions;
using DriverAggregate = Domain.Drivers.Driver;
using ShipmentAggregate = Domain.Shipments.Shipment;
using ShiftAggregate = Domain.Shifts.Shift;
using VehicleAggregate = Domain.Vehicles.Vehicle;
using WarehouseAggregate = Domain.Warehouse.Warehouse;

namespace Application.Tests.Features.Dashboard;

/// <summary>
/// Handler-level tests for the dashboard aggregates. The handler must ignore
/// paging entirely: every counter comes from the full table.
/// </summary>
public class DashboardSummaryQueryHandlerTests
{
    [Fact]
    public async Task Handle_WithNoData_Should_ReturnZeros()
    {
        var handler = new GetDashboardSummaryQueryHandler(
            new FakeShipmentRepository(),
            new FakeDriverRepository(),
            new FakeShiftRepository(),
            new FakeVehicleRepository(),
            new FakeWarehouseRepository(),
            new FakeInventoryItemRepository(),
            new FakeInvoiceRepository(),
            new FakeClaimRepository(),
            new FakePaymentRepository());

        var result = await handler.Handle(
            new GetDashboardSummaryQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(
            new DashboardSummaryResponse(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0m));
    }

    [Fact]
    public async Task Handle_Should_CountAcrossTheFullDataSet()
    {
        // Shipments: one draft, one in transit, one delivered.
        var shipments = new FakeShipmentRepository(
            NewShipment("TRK-1"),
            DispatchedShipment("TRK-2"),
            DeliveredShipment("TRK-3"));

        // Drivers: one active, one suspended.
        var drivers = new FakeDriverRepository();
        var uniqueness = new FakeDriverUniquenessChecker(drivers);

        var activeDriver = HireDriver(drivers, uniqueness, "Active Driver", "LIC-1");
        var suspendedDriver = HireDriver(drivers, uniqueness, "Suspended Driver", "LIC-2");
        suspendedDriver.Suspend(DriverSuspensionReason.AdminAction).IsSuccess.Should().BeTrue();

        // Shifts: one active, one planned.
        var activeShift = ShiftAggregate
            .Create(activeDriver.Id, DateTime.UtcNow, DateTime.UtcNow.AddHours(8))
            .Value;
        activeShift.Start().IsSuccess.Should().BeTrue();
        var plannedShift = ShiftAggregate
            .Create(suspendedDriver.Id, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(1).AddHours(8))
            .Value;
        var shifts = new FakeShiftRepository(activeShift, plannedShift);

        // Vehicles: two tracked units.
        var vehicles = new FakeVehicleRepository();
        SeedVehicle(vehicles, "ABC-123", "Volvo");
        SeedVehicle(vehicles, "XYZ-987", "Scania");

        // Warehouses: one active, one deactivated.
        var activeWarehouse = NewWarehouse("Main Warehouse");
        var retiredWarehouse = NewWarehouse("Old Warehouse");
        retiredWarehouse.Deactivate().IsSuccess.Should().BeTrue();
        var warehouses = new FakeWarehouseRepository(activeWarehouse, retiredWarehouse);

        // Inventory: two active items (one below threshold) and one inactive.
        var healthyItem = NewInventoryItem("SKU-1", quantity: 10, threshold: 5);
        var lowItem = NewInventoryItem("SKU-2", quantity: 2, threshold: 5);
        var inactiveItem = NewInventoryItem("SKU-3", quantity: 0, threshold: 5);
        inactiveItem.Deactivate().IsSuccess.Should().BeTrue();
        var inventory = new FakeInventoryItemRepository(healthyItem, lowItem, inactiveItem);

        // Invoices and claims.
        var invoices = new FakeInvoiceRepository(
            Invoice.Create().Value,
            Invoice.Create().Value);

        var submittedClaim = NewClaim();
        var underReviewClaim = NewClaim();
        underReviewClaim.StartReview().IsSuccess.Should().BeTrue();
        var claims = new FakeClaimRepository(submittedClaim, underReviewClaim);

        // Payments: two processed (150 total) and one pending.
        var invoiceId = Invoice.Create().Value.Id;
        var payments = new FakePaymentRepository(
            ProcessedPayment(invoiceId, 100, "TX-1"),
            ProcessedPayment(invoiceId, 50, "TX-2"),
            PendingPayment(invoiceId, 30));

        var handler = new GetDashboardSummaryQueryHandler(
            shipments,
            drivers,
            shifts,
            vehicles,
            warehouses,
            inventory,
            invoices,
            claims,
            payments);

        var result = await handler.Handle(
            new GetDashboardSummaryQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var summary = result.Value;

        summary.TotalShipments.Should().Be(3);
        summary.InTransitShipments.Should().Be(1);
        summary.DeliveredShipments.Should().Be(1);

        summary.TotalDrivers.Should().Be(2);
        summary.ActiveDrivers.Should().Be(1);
        summary.ActiveShifts.Should().Be(1);
        summary.TrackedVehicles.Should().Be(2);

        summary.TotalWarehouses.Should().Be(1);
        summary.TotalInventoryItems.Should().Be(2);
        summary.LowStockItems.Should().Be(1);

        summary.TotalInvoices.Should().Be(2);
        summary.PendingClaims.Should().Be(2);
        summary.TotalPaidAmount.Should().Be(150m);
    }

    // ─────────────────────────── Helpers ───────────────────────────

    private static ShipmentAggregate NewShipment(string trackingNumber)
        => ShipmentAggregate.Create(
            "SND-123",
            DeliveryAddress.Create("123 Main St", "Cairo", "Cairo Gov", "11511", "Egypt").Value,
            trackingNumber).Value;

    private static ShipmentAggregate DispatchedShipment(string trackingNumber)
    {
        var shipment = NewShipment(trackingNumber);
        shipment.AddPackage(
            "Laptop",
            Weight.InKilograms(5m),
            Dimensions.InCentimeters(10m, 10m, 10m));
        shipment.AssignCarrier("Aramex").IsSuccess.Should().BeTrue();
        shipment.Dispatch().IsSuccess.Should().BeTrue();
        return shipment;
    }

    private static ShipmentAggregate DeliveredShipment(string trackingNumber)
    {
        var shipment = DispatchedShipment(trackingNumber);
        shipment.MarkDelivered(DateTime.UtcNow).IsSuccess.Should().BeTrue();
        return shipment;
    }

    private static DriverAggregate HireDriver(
        FakeDriverRepository repository,
        FakeDriverUniquenessChecker uniqueness,
        string name,
        string licenseNumber)
    {
        var license = DriverLicense
            .Create(licenseNumber, DateTime.UtcNow.AddYears(1), "B")
            .Value;
        var driver = DriverAggregate.Hire(name, license, uniqueness).Value;
        repository.AddAsync(driver).Wait();
        return driver;
    }

    private static void SeedVehicle(
        FakeVehicleRepository repository,
        string plateNumber,
        string model)
    {
        var plate = VehiclePlateNumber.Create(plateNumber).Value;
        var specification = VehicleSpecification.Create(model, 2020, "Diesel").Value;
        var vehicle = VehicleAggregate.Register(plate, specification, repository).Value;
        repository.AddAsync(vehicle).Wait();
    }

    private static WarehouseAggregate NewWarehouse(string name)
        => WarehouseAggregate.Create(
            WarehouseId.New(),
            name,
            Address.Create("Street", "City", "Country", "12345").Value).Value;

    private static InventoryItem NewInventoryItem(string sku, int quantity, int threshold)
        => InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create(sku, "Widget").Value,
            StockLevel.Create(quantity, threshold).Value,
            Weight.Create(2, WeightUnit.Kg).Value).Value;

    private static InsuranceClaim NewClaim()
        => InsuranceClaim.Submit(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ClaimAmount.Of(100, "USD"),
            "Damaged parcel").Value;

    private static Payment ProcessedPayment(
        Domain.Invoices.ValueObjects.InvoiceId invoiceId,
        decimal amount,
        string reference)
    {
        var payment = Payment.Create(invoiceId, amount, PaymentMethod.Cash().Value).Value;
        payment.Process(reference).IsSuccess.Should().BeTrue();
        return payment;
    }

    private static Payment PendingPayment(
        Domain.Invoices.ValueObjects.InvoiceId invoiceId,
        decimal amount)
        => Payment.Create(invoiceId, amount, PaymentMethod.Cash().Value).Value;
}
