using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Enums;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace LogisticsHub.Infrastructure.Persistence.Mongo;

/// <summary>
/// Implementación del read model sobre Mongo. Las escrituras de acá las dispara
/// el consumidor de Kafka, nunca los command handlers.
/// </summary>
public sealed class ShipmentReadStore : IShipmentReadStore
{
    private readonly IMongoCollection<ShipmentDocument> _collection;

    public ShipmentReadStore(IMongoClient client, IOptions<MongoSettings> settings)
    {
        var config = settings.Value;
        _collection = client.GetDatabase(config.Database)
                            .GetCollection<ShipmentDocument>(config.ShipmentsCollection);
    }

    public async Task<ShipmentDto?> GetAsync(Guid id, CancellationToken ct)
    {
        var documento = await _collection.Find(d => d.Id == id).FirstOrDefaultAsync(ct);
        return documento is null ? null : MapearADto(documento);
    }

    public async Task<IReadOnlyList<TrackingEventDto>> GetTrackingAsync(Guid id, CancellationToken ct)
    {
        // Proyección: trae solo el array de tracking, no el documento entero.
        var proyeccion = Builders<ShipmentDocument>.Projection.Expression(d => d.Tracking);

        var tracking = await _collection.Find(d => d.Id == id).Project(proyeccion).FirstOrDefaultAsync(ct);

        return tracking is null
            ? []
            : tracking.OrderBy(t => t.OccurredAt)
                      .Select(t => new TrackingEventDto(t.Status, t.Location, t.OccurredAt))
                      .ToList();
    }

    public Task UpsertAsync(ShipmentDto shipment, CancellationToken ct)
    {
        var documento = MapearADocumento(shipment);

        // Upsert idempotente: si el evento se reentrega, el documento queda igual.
        return _collection.ReplaceOneAsync(
            d => d.Id == shipment.Id,
            documento,
            new ReplaceOptions { IsUpsert = true },
            ct);
    }

    public Task AppendTrackingAsync(Guid id, TrackingEventDto evento, ShipmentStatus status, CancellationToken ct)
    {
        var update = Builders<ShipmentDocument>.Update
            .Push(d => d.Tracking, new TrackingEventDocument
            {
                Status = evento.Status,
                Location = evento.Location,
                OccurredAt = evento.OccurredAt
            })
            .Set(d => d.Status, status)
            .Set(d => d.UpdatedAt, evento.OccurredAt);

        return _collection.UpdateOneAsync(d => d.Id == id, update, cancellationToken: ct);
    }

    private static ShipmentDto MapearADto(ShipmentDocument d) => new(
        d.Id,
        d.TrackingNumber,
        new AddressDto(d.Origin.Street, d.Origin.City, d.Origin.Country, d.Origin.PostalCode),
        new AddressDto(d.Destination.Street, d.Destination.City, d.Destination.Country, d.Destination.PostalCode),
        d.Carrier,
        d.Status,
        d.WeightKg,
        d.CreatedAt,
        d.UpdatedAt,
        d.Tracking.OrderBy(t => t.OccurredAt)
                  .Select(t => new TrackingEventDto(t.Status, t.Location, t.OccurredAt))
                  .ToList());

    private static ShipmentDocument MapearADocumento(ShipmentDto s) => new()
    {
        Id = s.Id,
        TrackingNumber = s.TrackingNumber,
        Origin = new AddressDocument
        {
            Street = s.Origin.Street, City = s.Origin.City,
            Country = s.Origin.Country, PostalCode = s.Origin.PostalCode
        },
        Destination = new AddressDocument
        {
            Street = s.Destination.Street, City = s.Destination.City,
            Country = s.Destination.Country, PostalCode = s.Destination.PostalCode
        },
        Carrier = s.Carrier,
        Status = s.Status,
        WeightKg = s.WeightKg,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt,
        Tracking = s.Tracking.Select(t => new TrackingEventDocument
        {
            Status = t.Status, Location = t.Location, OccurredAt = t.OccurredAt
        }).ToList()
    };
}
