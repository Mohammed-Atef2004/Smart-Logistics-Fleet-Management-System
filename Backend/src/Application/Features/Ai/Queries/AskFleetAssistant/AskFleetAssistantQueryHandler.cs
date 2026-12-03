using System.Text.Json;
using Application.Common.Ai;
using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Inventory;
using Domain.SharedKernel;
using Domain.Shipments;
using Domain.Vehicles;

namespace Application.Features.Ai.Queries.AskFleetAssistant;

public sealed class AskFleetAssistantQueryHandler
    : IRequestHandler<AskFleetAssistantQuery, Result<FleetAssistantAnswerDto>>
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IShipmentRepository _shipmentRepository;
    private readonly IClaimRepository _claimRepository;
    private readonly IInventoryItemRepository _inventoryRepository;
    private readonly IAiService _aiService;

    public AskFleetAssistantQueryHandler(
        IVehicleRepository vehicleRepository,
        IShipmentRepository shipmentRepository,
        IClaimRepository claimRepository,
        IInventoryItemRepository inventoryRepository,
        IAiService aiService)
    {
        _vehicleRepository = vehicleRepository;
        _shipmentRepository = shipmentRepository;
        _claimRepository = claimRepository;
        _inventoryRepository = inventoryRepository;
        _aiService = aiService;
    }

    public async Task<Result<FleetAssistantAnswerDto>> Handle(
        AskFleetAssistantQuery request,
        CancellationToken cancellationToken)
    {
        var question = request.Question?.Trim();

        if (string.IsNullOrWhiteSpace(question))
            return Result<FleetAssistantAnswerDto>.Failure(AiErrors.InvalidQuestion);

        if (question.Length > 1_000)
            question = question[..1_000];

        var now = DateTime.UtcNow;
        var metrics = LoadMetrics();
        var snapshot = JsonSerializer.Serialize(new
        {
            generatedAt = now,
            metrics
        });

        var deterministicAnswer = BuildSnapshotAnswer(metrics, now);
        var answer = deterministicAnswer;
        var aiUsed = false;

        if (_aiService.IsConfigured)
        {
            var response = await _aiService.CompleteAsync(
                new AiChatRequest(
                    SystemPrompt:
                        "You are a fleet operations assistant. " + AiPrompt.GroundingRule + " " +
                        "Answer in at most 120 words. Use only the snapshot metrics.",
                    UserPrompt:
                        AiPrompt.Fence("question", question) + "\n" +
                        AiPrompt.Fence("snapshot", snapshot),
                    Temperature: 0.1,
                    MaxOutputTokens: 500),
                cancellationToken);

            if (response.IsSuccess && !string.IsNullOrWhiteSpace(response.Value.Content))
            {
                answer = AiPrompt.Clean(response.Value.Content, 2_000);
                aiUsed = true;
            }
        }

        return Result<FleetAssistantAnswerDto>.Success(new FleetAssistantAnswerDto(
            answer,
            metrics,
            ["vehicles", "shipments", "claims", "inventory"],
            now,
            aiUsed));
    }

    private IReadOnlyDictionary<string, int> LoadMetrics()
    {
        var vehiclesByStatus = _vehicleRepository.EntityQuery
            .GroupBy(v => v.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToList();

        var totalVehicles = vehiclesByStatus.Sum(item => item.Count);

        var totalShipments = _shipmentRepository.EntityQuery.Count();

        var shipmentsInTransit = _shipmentRepository.EntityQuery
            .Count(s => s.Tracking.Status == Domain.Shipments.Enums.ShipmentStatus.InTransit);

        var pendingClaims = _claimRepository.EntityQuery
            .Count(c => c.Status == ClaimStatus.Submitted || c.Status == ClaimStatus.UnderReview);

        var activeInventory = _inventoryRepository.EntityQuery
            .Count(i => i.IsActive);

        var inventoryNeedingReorder = _inventoryRepository.EntityQuery
            .Count(i => i.IsActive && i.StockLevel.Quantity <= i.StockLevel.ReorderThreshold);

        return new Dictionary<string, int>
        {
            ["vehiclesTotal"] = totalVehicles,
            ["vehiclesAvailable"] = vehiclesByStatus
                .FirstOrDefault(item => item.Status == Domain.Vehicles.Enums.VehicleStatus.Available)?.Count ?? 0,
            ["vehiclesInUse"] = vehiclesByStatus
                .FirstOrDefault(item => item.Status == Domain.Vehicles.Enums.VehicleStatus.InUse)?.Count ?? 0,
            ["vehiclesInMaintenance"] = vehiclesByStatus
                .FirstOrDefault(item => item.Status == Domain.Vehicles.Enums.VehicleStatus.InMaintenance)?.Count ?? 0,
            ["shipmentsTotal"] = totalShipments,
            ["shipmentsInTransit"] = shipmentsInTransit,
            ["claimsPending"] = pendingClaims,
            ["inventoryActive"] = activeInventory,
            ["inventoryNeedingReorder"] = inventoryNeedingReorder
        };
    }

    private static string BuildSnapshotAnswer(
        IReadOnlyDictionary<string, int> metrics,
        DateTime now)
        => $"Fleet snapshot at {now:yyyy-MM-dd HH:mm} UTC: " +
           $"{metrics["vehiclesTotal"]} vehicles " +
           $"({metrics["vehiclesAvailable"]} available, {metrics["vehiclesInUse"]} in use, " +
           $"{metrics["vehiclesInMaintenance"]} in maintenance), " +
           $"{metrics["shipmentsTotal"]} shipments with {metrics["shipmentsInTransit"]} in transit, " +
           $"{metrics["claimsPending"]} claims pending review, and " +
           $"{metrics["inventoryNeedingReorder"]} of {metrics["inventoryActive"]} active inventory items at or below the reorder point. " +
           "AI narrative is disabled; these figures come directly from the database.";
}
