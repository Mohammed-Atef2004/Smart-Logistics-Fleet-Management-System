namespace Application.Features.Shipment.DTOs;

/// <summary>Flat read model for a checkpoint the shipment passed through.</summary>
public sealed class RoutePointDto
{
    public Guid Id { get; set; }

    public string Location { get; set; } = default!;

    public string Description { get; set; } = default!;

    public DateTime ArrivedAt { get; set; }

    public string Type { get; set; } = default!;
}
