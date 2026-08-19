using LogisticsHub.Domain.Enums;
using MongoDB.Bson.Serialization.Attributes;

namespace LogisticsHub.Infrastructure.Persistence.Mongo;

/// <summary>
/// Documento del read model. Está desnormalizado a propósito: el historial va
/// embebido para que una consulta de tracking sea una sola lectura por _id.
/// </summary>
public sealed class ShipmentDocument
{
    [BsonId]
    public Guid Id { get; set; }

    public string TrackingNumber { get; set; } = string.Empty;
    public AddressDocument Origin { get; set; } = new();
    public AddressDocument Destination { get; set; } = new();
    public string Carrier { get; set; } = string.Empty;

    [BsonRepresentation(MongoDB.Bson.BsonType.String)]
    public ShipmentStatus Status { get; set; }

    public decimal WeightKg { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<TrackingEventDocument> Tracking { get; set; } = [];
}

public sealed class AddressDocument
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
}

public sealed class TrackingEventDocument
{
    [BsonRepresentation(MongoDB.Bson.BsonType.String)]
    public ShipmentStatus Status { get; set; }

    public string Location { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
}
