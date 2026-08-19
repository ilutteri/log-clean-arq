using LogisticsHub.Application.Interfaces;
using LogisticsHub.Domain.Events;
using MediatR;

namespace LogisticsHub.Application.Shipments.Commands.UpdateShipmentStatus;

/// <summary>
/// Carga el agregado, le pide que transicione (él valida si puede) y publica el
/// delta para que el read model se actualice.
/// </summary>
public sealed class UpdateShipmentStatusCommandHandler : IRequestHandler<UpdateShipmentStatusCommand>
{
    private readonly IShipmentRepository _repository;
    private readonly IEventPublisher _publisher;

    public UpdateShipmentStatusCommandHandler(IShipmentRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task Handle(UpdateShipmentStatusCommand request, CancellationToken cancellationToken)
    {
        var shipment = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"No existe un envío con id '{request.Id}'.");

        // Si la transición no está permitida el agregado lanza y no se persiste nada.
        shipment.ChangeStatus(request.Status, request.Location);

        await _repository.SaveChangesAsync(cancellationToken);

        // ponytail: doble escritura SQL + Kafka sin transacción común.
        // Si el publish falla después del commit, Mongo queda desincronizado.
        // Mejora: tabla Outbox en SQLite + BackgroundService que la drene.
        var evento = new ShipmentStatusChangedEvent(
            Guid.NewGuid(),
            shipment.Id,
            shipment.Status,
            request.Location,
            shipment.UpdatedAt);

        await _publisher.PublishAsync(shipment.Id.ToString(), evento, cancellationToken);
    }
}
