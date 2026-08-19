using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Entities;
using LogisticsHub.Domain.Events;
using LogisticsHub.Domain.ValueObjects;
using MediatR;

namespace LogisticsHub.Application.Shipments.Commands.CreateShipment;

/// <summary>
/// Persiste el envío en el store de escritura y publica el evento que el
/// consumidor usará para construir el read model en Mongo.
/// </summary>
public sealed class CreateShipmentCommandHandler : IRequestHandler<CreateShipmentCommand, Guid>
{
    private readonly IShipmentRepository _repository;
    private readonly IEventPublisher _publisher;

    public CreateShipmentCommandHandler(IShipmentRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Guid> Handle(CreateShipmentCommand request, CancellationToken cancellationToken)
    {
        var shipment = Shipment.Create(
            MapearDireccion(request.Origin),
            MapearDireccion(request.Destination),
            request.Carrier,
            request.WeightKg);

        await _repository.AddAsync(shipment, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // ponytail: doble escritura SQL + Kafka sin transacción común.
        // Si el publish falla después del commit, Mongo queda desincronizado.
        // Mejora: tabla Outbox en SQLite + BackgroundService que la drene.
        var evento = new ShipmentCreatedEvent(
            Guid.NewGuid(),
            shipment.Id,
            shipment.TrackingNumber,
            shipment.Origin,
            shipment.Destination,
            shipment.Carrier,
            shipment.WeightKg,
            shipment.CreatedAt);

        await _publisher.PublishAsync(shipment.Id.ToString(), evento, cancellationToken);

        return shipment.Id;
    }

    private static Address MapearDireccion(AddressDto dto) =>
        new(dto.Street, dto.City, dto.Country, dto.PostalCode);
}
