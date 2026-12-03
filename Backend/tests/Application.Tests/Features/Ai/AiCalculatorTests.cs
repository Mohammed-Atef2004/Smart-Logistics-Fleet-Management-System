using Application.Features.Claims.Queries.ClaimRisk;
using Application.Features.Inventory.Queries.DemandForecast;
using Application.Features.Shipment.Queries.PredictEta;
using Application.Features.Vehicle.Queries.FuelAnomalies;
using Application.Features.Vehicle.Queries.MaintenanceForecast;
using Domain.Shipments.Enums;
using Domain.Vehicles;
using FluentAssertions;

namespace Application.Tests.Features.Ai;

/// <summary>
/// Pins the deterministic calculators that every AI feature falls back to.
/// These tests do not need a provider, a database or the wall clock.
/// </summary>
public class AiCalculatorTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    // ───────────────────────── Maintenance ─────────────────────────

    [Fact]
    public void Maintenance_Overdue_With_High_Odometer_Should_Be_Critical()
    {
        var result = MaintenanceRiskCalculator.Assess(new MaintenanceRiskInput(
            Now,
            LastCompletedMaintenanceUtc: Now.AddDays(-400),
            NextScheduledMaintenanceUtc: Now.AddDays(-20),
            OdometerReading: 260_000m,
            CurrentlyInMaintenance: false));

        result.RiskLevel.Should().Be("Critical");
        result.RiskScore.Should().BeGreaterThanOrEqualTo(75);
        result.Reasons.Should().Contain(reason => reason.Contains("overdue"));
    }

    [Fact]
    public void Maintenance_Recent_Service_Should_Be_Low()
    {
        var result = MaintenanceRiskCalculator.Assess(new MaintenanceRiskInput(
            Now,
            LastCompletedMaintenanceUtc: Now.AddDays(-20),
            NextScheduledMaintenanceUtc: Now.AddDays(30),
            OdometerReading: 20_000m,
            CurrentlyInMaintenance: false));

        result.RiskLevel.Should().Be("Low");
        result.PredictedMaintenanceDateUtc.Should().Be(Now.AddDays(30));
    }

    // ───────────────────────── Fuel anomaly ─────────────────────────

    [Fact]
    public void Fuel_Latest_Spike_Should_Be_Flagged()
    {
        var readings = FuelReadings(10m, 10m, 10m, 20m);

        var result = FuelAnomalyDetector.Detect(readings);

        result.Should().NotBeNull();
        result!.Severity.Should().Be("High");
        result.DeviationPercent.Should().Be(100m);
        result.BaselineLitersPer100Km.Should().Be(10m);
    }

    [Fact]
    public void Fuel_Stable_Consumption_Should_Not_Be_Flagged()
    {
        var readings = FuelReadings(10m, 10m, 10m, 10m);

        FuelAnomalyDetector.Detect(readings).Should().BeNull();
    }

    [Fact]
    public void Fuel_With_Too_Little_History_Should_Be_Skipped()
    {
        var readings = FuelReadings(10m, 20m);

        FuelAnomalyDetector.Detect(readings).Should().BeNull();
    }

    private static List<VehicleFuelReading> FuelReadings(params decimal[] consumptions)
    {
        var vehicleId = Guid.NewGuid();
        var readings = new List<VehicleFuelReading>();
        var odometer = 1_000m;

        // First reading establishes the odometer; the rest carry consumption.
        readings.Add(VehicleFuelReading.Create(
            vehicleId, 40m, odometer, null, Now.AddDays(-consumptions.Length)).Value);

        for (var i = 0; i < consumptions.Length; i++)
        {
            var previous = odometer;
            odometer += 10m / consumptions[i] * 100m; // litres / (L/100km) * 100 = km

            readings.Add(VehicleFuelReading.Create(
                vehicleId,
                10m,
                odometer,
                previous,
                Now.AddDays(-consumptions.Length + i + 1)).Value);
        }

        return readings;
    }

    // ───────────────────────── Claim risk ─────────────────────────

    [Fact]
    public void Claim_With_Many_Signals_Should_Be_High_Risk()
    {
        var result = ClaimRiskCalculator.Assess(new ClaimRiskInput(
            ClaimAmount: 60_000m,
            CustomerAverageAmount: 5_000m,
            CustomerClaimCountLastYear: 6,
            ClaimsForSameShipment: 2,
            HasSupportingDocument: false,
            DescriptionLength: 10,
            ItemCount: 0));

        result.RiskLevel.Should().Be("Critical");
        result.Reasons.Should().Contain(reason => reason.Contains("same shipment") || reason.Contains("Shipment already"));
    }

    [Fact]
    public void Claim_With_Clean_History_Should_Be_Low_Risk()
    {
        var result = ClaimRiskCalculator.Assess(new ClaimRiskInput(
            1_000m, 1_000m, 0, 1, true, 200, 2));

        result.RiskLevel.Should().Be("Low");
        result.Reasons.Should().ContainSingle();
    }

    // ───────────────────────── Demand forecast ─────────────────────────

    [Fact]
    public void Demand_Forecast_Should_Project_Outflow_And_Suggest_Order()
    {
        var result = DemandForecastCalculator.Calculate(new DemandForecastInput(
            CurrentQuantity: 50,
            ReorderThreshold: 20,
            OutflowUnits: 900,
            LookbackDays: 90,
            HorizonDays: 30,
            LeadTimeDays: 14));

        result.AverageDailyDemand.Should().Be(10m);
        result.ForecastUnits.Should().Be(300);
        result.SuggestedReorderPoint.Should().Be(210); // 140 lead time + 70 safety
        result.RecommendedOrderQuantity.Should().Be(460); // 300 + 210 - 50
        result.DaysUntilStockOut.Should().Be(5);
        result.RiskLevel.Should().Be("Critical");
    }

    [Fact]
    public void Demand_Without_History_Should_Not_Invent_Demand()
    {
        var result = DemandForecastCalculator.Calculate(new DemandForecastInput(
            100, 20, 0, 90, 30));

        result.AverageDailyDemand.Should().Be(0m);
        result.ForecastUnits.Should().Be(0);
        result.RecommendedOrderQuantity.Should().Be(0);
        result.DaysUntilStockOut.Should().BeNull();
        result.RiskLevel.Should().Be("Low");
    }

    // ───────────────────────── ETA ─────────────────────────

    [Fact]
    public void Eta_Should_Use_Carrier_Date_And_Report_Confidence()
    {
        var result = EtaEstimator.Estimate(new EtaEstimateInput(
            Now,
            CreatedAtUtc: Now.AddDays(-2),
            EstimatedDeliveryDateUtc: Now.AddDays(2),
            DeliveredAtUtc: null,
            ShipmentStatus.InTransit,
            HasCarrier: true,
            RoutePointCount: 2,
            PackageCount: 1,
            ShipmentPriority.Standard));

        result.PredictedDeliveryDateUtc.Should().Be(Now.AddDays(2));
        result.ConfidenceScore.Should().BeGreaterThan(70);
        result.DelayRisk.Should().Be("Low");
    }

    [Fact]
    public void Eta_Past_Promise_With_No_Carrier_Should_Be_High_Risk()
    {
        var result = EtaEstimator.Estimate(new EtaEstimateInput(
            Now,
            CreatedAtUtc: Now.AddDays(-10),
            EstimatedDeliveryDateUtc: Now.AddDays(-2),
            DeliveredAtUtc: null,
            ShipmentStatus.Created,
            HasCarrier: false,
            RoutePointCount: 0,
            PackageCount: 0,
            ShipmentPriority.Economy));

        result.DelayRisk.Should().Be("Critical");
        result.Reasons.Should().Contain(reason => reason.Contains("past"));
    }

    [Fact]
    public void Delivered_Shipment_Should_Have_Certain_Eta()
    {
        var deliveredAt = Now.AddHours(-1);

        var result = EtaEstimator.Estimate(new EtaEstimateInput(
            Now,
            CreatedAtUtc: Now.AddDays(-5),
            EstimatedDeliveryDateUtc: Now,
            DeliveredAtUtc: deliveredAt,
            ShipmentStatus.Delivered,
            HasCarrier: true,
            RoutePointCount: 3,
            PackageCount: 2,
            ShipmentPriority.Standard));

        result.PredictedDeliveryDateUtc.Should().Be(deliveredAt);
        result.ConfidenceScore.Should().Be(100);
        result.DelayRisk.Should().Be("Low");
    }
}
