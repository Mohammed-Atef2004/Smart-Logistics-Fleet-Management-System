using System.Text;
using Application.Common.Ai;
using Application.Features.Ai.Queries.AskFleetAssistant;
using Application.Features.Claims.Commands.ExtractClaimDocument;
using Application.Features.Claims.Queries.ClaimRisk;
using Application.Features.Inventory.Queries.DemandForecast;
using Application.Features.Shipment.Queries.PredictEta;
using Application.Features.Vehicle.Queries.FuelAnomalies;
using Application.Features.Vehicle.Queries.MaintenanceForecast;
using Application.Tests.Fakes;
using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using Domain.Inventory;
using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.Enums;
using Domain.Shipments.Errors;
using Domain.Shipments.ValueObjects;
using Domain.Vehicles;
using Domain.Vehicles.Errors;
using Domain.Vehicles.ValueObjects;
using FluentAssertions;
using ShipmentWeightUnit = Domain.Shipments.Enums.WeightUnit;
using ShipmentAggregate = Domain.Shipments.Shipment;
using VehicleAggregate = Domain.Vehicles.Vehicle;

namespace Application.Tests.Features.Ai;

/// <summary>
/// End-to-end handler tests for the six AI-enhanced slices. Every test runs
/// without a provider; the AI-enabled cases install a responder on the fake.
/// </summary>
public class AiHandlerTests
{
    // ───────────────────────── Builders ─────────────────────────

    private static VehicleAggregate NewVehicle(string plate = "ABC-123")
    {
        var checker = new FakeVehicleRepository();

        return VehicleAggregate.Register(
            VehiclePlateNumber.Create(plate).Value,
            VehicleSpecification.Create("Volvo", 2020, "Diesel").Value,
            checker).Value;
    }

    private static InventoryItem NewItem(
        string sku = "SKU-1",
        int quantity = 50,
        int threshold = 20)
        => InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create(sku, "Widget").Value,
            StockLevel.Create(quantity, threshold).Value,
            Weight.Create(2, ShipmentWeightUnit.Kg).Value).Value;

    private static ShipmentAggregate NewDispatchedShipment(string tracking = "TRK-1")
    {
        var address = DeliveryAddress.Create(
            "1 Main St", "Cairo", "Cairo", "11511", "Egypt").Value;

        var shipment = ShipmentAggregate.Create("SENDER-1", address, tracking).Value;
        shipment.AddPackage("Laptop", Weight.InKilograms(5), Dimensions.InCentimeters(10, 10, 10));
        shipment.AssignCarrier("Aramex", DateTime.UtcNow.AddDays(3));
        shipment.Dispatch();
        return shipment;
    }

    private static InsuranceClaim NewClaim(
        decimal amount = 5_000m,
        string description = "Damaged parcel",
        Guid? shipmentId = null,
        Guid? customerId = null)
        => InsuranceClaim.Submit(
            shipmentId ?? Guid.NewGuid(),
            customerId ?? Guid.NewGuid(),
            ClaimAmount.Of(amount, "USD"),
            description).Value;

    private static List<VehicleFuelReading> FuelReadings(Guid vehicleId)
    {
        var readings = new List<VehicleFuelReading>();
        var odometer = 1_000m;
        var start = DateTime.UtcNow.AddDays(-10);

        readings.Add(VehicleFuelReading.Create(vehicleId, 40m, odometer, null, start).Value);

        foreach (var consumption in new[] { 10m, 10m, 10m, 20m })
        {
            var previous = odometer;
            odometer += 10m / consumption * 100m;

            readings.Add(VehicleFuelReading.Create(
                vehicleId, 10m, odometer, previous, start.AddDays(readings.Count)).Value);
        }

        return readings;
    }

    // ───────────────────────── Maintenance ─────────────────────────

    [Fact]
    public async Task MaintenanceForecast_Without_Ai_Should_Return_Deterministic_Result()
    {
        var vehicle = NewVehicle();
        var ai = new FakeAiService();
        var handler = new GetMaintenanceForecastQueryHandler(
            new FakeVehicleRepository(vehicle),
            new FakeVehicleFuelReadingRepository(),
            ai);

        var result = await handler.Handle(new GetMaintenanceForecastQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Vehicles.Should().ContainSingle();
        result.Value.AiUsed.Should().BeFalse();
        result.Value.Vehicles[0].RiskLevel.Should().NotBeNullOrWhiteSpace();
        ai.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task MaintenanceForecast_With_Ai_Should_Use_The_Summary()
    {
        var vehicle = NewVehicle();
        var ai = new FakeAiService { IsConfigured = true };
        ai.RespondWith("""{"summary":"Fleet is healthy.","recommendation":"Keep the schedule."}""");

        var handler = new GetMaintenanceForecastQueryHandler(
            new FakeVehicleRepository(vehicle),
            new FakeVehicleFuelReadingRepository(),
            ai);

        var result = await handler.Handle(new GetMaintenanceForecastQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.AiUsed.Should().BeTrue();
        result.Value.Summary.Should().Be("Fleet is healthy.");
        result.Value.Recommendation.Should().Be("Keep the schedule.");
        ai.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task MaintenanceForecast_Unknown_Vehicle_Should_Fail()
    {
        var handler = new GetMaintenanceForecastQueryHandler(
            new FakeVehicleRepository(),
            new FakeVehicleFuelReadingRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new GetMaintenanceForecastQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Vehicle.NotFound");
    }

    // ───────────────────────── Fuel anomalies ─────────────────────────

    [Fact]
    public async Task FuelAnomalies_Should_Report_A_Spike()
    {
        var vehicle = NewVehicle();
        var readings = FuelReadings(vehicle.Id.Value);
        var handler = new DetectFuelAnomaliesQueryHandler(
            new FakeVehicleRepository(vehicle),
            new FakeVehicleFuelReadingRepository(readings.ToArray()),
            new FakeAiService());

        var result = await handler.Handle(new DetectFuelAnomaliesQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Anomalies.Should().ContainSingle();
        result.Value.Anomalies[0].Severity.Should().Be("High");
        result.Value.Anomalies[0].DeviationPercent.Should().Be(100m);
        result.Value.AiUsed.Should().BeFalse();
    }

    [Fact]
    public async Task FuelAnomalies_Unknown_Vehicle_Should_Fail()
    {
        var handler = new DetectFuelAnomaliesQueryHandler(
            new FakeVehicleRepository(),
            new FakeVehicleFuelReadingRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new DetectFuelAnomaliesQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Vehicle.NotFound");
    }

    // ───────────────────────── Claim risk ─────────────────────────

    [Fact]
    public async Task ClaimRisk_Missing_Claim_Should_Fail()
    {
        var handler = new GetClaimRiskQueryHandler(
            new FakeClaimRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new GetClaimRiskQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.NotFound);
    }

    [Fact]
    public async Task ClaimRisk_Should_Score_And_Explain()
    {
        var shipmentId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var current = NewClaim(5_000m, "short", shipmentId, customerId);

        var history = Enumerable.Range(0, 5)
            .Select(_ => NewClaim(5_000m, "Older claim with a long enough description.", shipmentId, customerId))
            .ToArray();

        var handler = new GetClaimRiskQueryHandler(
            new FakeClaimRepository([current, .. history]),
            new FakeAiService());

        var result = await handler.Handle(
            new GetClaimRiskQuery(current.Id.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.RiskLevel.Should().Be("Critical");
        result.Value.Reasons.Should().NotBeEmpty();
        result.Value.AiUsed.Should().BeFalse();
    }

    // ───────────────────────── Demand forecast ─────────────────────────

    [Fact]
    public async Task DemandForecast_Should_Use_Stock_Movements()
    {
        var item = NewItem();
        var movement = InventoryMovement.Create(
            item.Id.Value,
            InventoryMovementType.StockRemoved,
            900,
            50,
            occurredAt: DateTime.UtcNow.AddDays(-10)).Value;

        var handler = new ForecastInventoryDemandQueryHandler(
            new FakeInventoryItemRepository(item),
            new FakeInventoryMovementRepository(movement),
            new FakeAiService());

        var result = await handler.Handle(
            new ForecastInventoryDemandQuery(item.Id.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().ContainSingle();

        var forecast = result.Value.Items[0];
        forecast.OutflowUnits.Should().Be(900);
        forecast.ForecastUnits.Should().Be(300);
        forecast.RecommendedOrderQuantity.Should().Be(460);
        forecast.RiskLevel.Should().Be("Critical");
    }

    [Fact]
    public async Task DemandForecast_Unknown_Item_Should_Fail()
    {
        var handler = new ForecastInventoryDemandQueryHandler(
            new FakeInventoryItemRepository(),
            new FakeInventoryMovementRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new ForecastInventoryDemandQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.NotFound);
    }

    // ───────────────────────── ETA ─────────────────────────

    [Fact]
    public async Task Eta_Unknown_Shipment_Should_Fail()
    {
        var handler = new PredictShipmentEtaQueryHandler(
            new FakeShipmentRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new PredictShipmentEtaQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ShipmentErrors.NotFound(Guid.Empty).Code);
    }

    [Fact]
    public async Task Eta_Delivered_Shipment_Should_Be_Certain()
    {
        var shipment = NewDispatchedShipment();
        shipment.MarkDelivered(DateTime.UtcNow, "recipient");

        var handler = new PredictShipmentEtaQueryHandler(
            new FakeShipmentRepository(shipment),
            new FakeAiService());

        var result = await handler.Handle(
            new PredictShipmentEtaQuery(shipment.Id.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Delivered");
        result.Value.ConfidenceScore.Should().Be(100);
        result.Value.DelayRisk.Should().Be("Low");
    }

    // ───────────────────────── Assistant ─────────────────────────

    [Fact]
    public async Task Assistant_Blank_Question_Should_Fail()
    {
        var handler = NewAssistantHandler(new FakeAiService());

        var result = await handler.Handle(
            new AskFleetAssistantQuery("   "),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.InvalidQuestion);
    }

    [Fact]
    public async Task Assistant_Should_Return_Snapshot_When_Ai_Disabled()
    {
        var vehicle = NewVehicle();
        var shipment = NewDispatchedShipment();
        var claim = NewClaim();
        var item = NewItem(quantity: 5, threshold: 10);

        var handler = NewAssistantHandler(
            new FakeAiService(),
            vehicle,
            shipment,
            claim,
            item);

        var result = await handler.Handle(
            new AskFleetAssistantQuery("How many vehicles do we have?"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.AiUsed.Should().BeFalse();
        result.Value.Metrics["vehiclesTotal"].Should().Be(1);
        result.Value.Metrics["claimsPending"].Should().Be(1);
        result.Value.Metrics["inventoryNeedingReorder"].Should().Be(1);
        result.Value.Answer.Should().Contain("Fleet snapshot");
    }

    [Fact]
    public async Task Assistant_With_Ai_Should_Use_The_Model_Answer()
    {
        var ai = new FakeAiService { IsConfigured = true };
        ai.RespondWith("We currently have one vehicle.");

        var handler = NewAssistantHandler(ai, NewVehicle());

        var result = await handler.Handle(
            new AskFleetAssistantQuery("How many vehicles do we have?"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.AiUsed.Should().BeTrue();
        result.Value.Answer.Should().Be("We currently have one vehicle.");
        ai.Requests.Should().ContainSingle();
    }

    private static AskFleetAssistantQueryHandler NewAssistantHandler(
        FakeAiService ai,
        params object[] seed)
    {
        var vehicles = seed.OfType<VehicleAggregate>().ToArray();
        var shipments = seed.OfType<ShipmentAggregate>().ToArray();
        var claims = seed.OfType<InsuranceClaim>().ToArray();
        var items = seed.OfType<InventoryItem>().ToArray();

        return new AskFleetAssistantQueryHandler(
            new FakeVehicleRepository(vehicles),
            new FakeShipmentRepository(shipments),
            new FakeClaimRepository(claims),
            new FakeInventoryItemRepository(items),
            ai);
    }

    // ───────────────────────── Document extraction ─────────────────────────

    [Fact]
    public async Task Extract_Unsupported_Content_Type_Should_Fail_Without_Calling_Ai()
    {
        var ai = new FakeAiService();
        var handler = new ExtractClaimDocumentCommandHandler(new FakeClaimRepository(), ai);

        var result = await handler.Handle(
            new ExtractClaimDocumentCommand(
                "claim.xml",
                "application/xml",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("<claim />"))),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.UnsupportedDocument);
        ai.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Extract_When_Ai_Not_Configured_Should_Fail()
    {
        var handler = new ExtractClaimDocumentCommandHandler(
            new FakeClaimRepository(),
            new FakeAiService());

        var result = await handler.Handle(
            new ExtractClaimDocumentCommand(
                "claim.txt",
                "text/plain",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("Claim text"))),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.NotConfigured);
    }

    [Fact]
    public async Task Extract_Should_Parse_And_Normalise_Model_Json()
    {
        var ai = new FakeAiService { IsConfigured = true };
        ai.RespondWith(
            """
            {
              "claimNumber": " CLM-1 ",
              "shipmentId": "11111111-1111-1111-1111-111111111111",
              "customerId": "not-a-guid",
              "description": "Broken screen",
              "totalAmount": 120.456,
              "currency": "usd",
              "documentDate": "2026-05-01",
              "items": [
                { "description": "Screen", "quantity": 2, "unitValue": 60.2 }
              ]
            }
            """);

        var handler = new ExtractClaimDocumentCommandHandler(new FakeClaimRepository(), ai);

        var result = await handler.Handle(
            new ExtractClaimDocumentCommand(
                "claim.txt",
                "text/plain; charset=utf-8",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("Claim text"))),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.ClaimNumber.Should().Be("CLM-1");
        result.Value.CustomerId.Should().BeNull();
        result.Value.Currency.Should().Be("USD");
        result.Value.TotalAmount.Should().Be(120.46m);
        result.Value.Items.Should().ContainSingle();
        result.Value.Items[0].Quantity.Should().Be(2);
        result.Value.Warnings.Should().Contain(warning => warning.Contains("customer"));
        result.Value.AiUsed.Should().BeTrue();
    }

    [Fact]
    public async Task Extract_Malformed_Model_Json_Should_Fail()
    {
        var ai = new FakeAiService { IsConfigured = true };
        ai.RespondWith("not-json");

        var handler = new ExtractClaimDocumentCommandHandler(new FakeClaimRepository(), ai);

        var result = await handler.Handle(
            new ExtractClaimDocumentCommand(
                "claim.txt",
                "text/plain",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("Claim text"))),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.InvalidResponse);
    }

    [Fact]
    public async Task Extract_For_Missing_Claim_Should_Fail_Before_Calling_Ai()
    {
        var ai = new FakeAiService { IsConfigured = true };
        var handler = new ExtractClaimDocumentCommandHandler(new FakeClaimRepository(), ai);

        var result = await handler.Handle(
            new ExtractClaimDocumentCommand(
                "claim.txt",
                "text/plain",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("Claim text")),
                ClaimId: Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.NotFound);
        ai.Requests.Should().BeEmpty();
    }
}
