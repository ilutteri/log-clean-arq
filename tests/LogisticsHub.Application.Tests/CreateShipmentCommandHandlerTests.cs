using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Commands.CreateShipment;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Domain.Entities;
using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.Events;
using NSubstitute;

namespace LogisticsHub.Application.Tests;

/// <summary>
/// El handler se prueba solo contra las interfaces de Application. Que alcance
/// con mockearlas es la prueba de que la capa no depende de Infrastructure.
/// </summary>
public class CreateShipmentCommandHandlerTests
{
    private readonly IShipmentRepository _repository = Substitute.For<IShipmentRepository>();
    private readonly IEventPublisher _publisher = Substitute.For<IEventPublisher>();

    private static CreateShipmentCommand ComandoValido() => new(
        new AddressDto("Av. Corrientes 1000", "Buenos Aires", "AR", "C1043"),
        new AddressDto("Rua Augusta 500", "Sao Paulo", "BR", "01304"),
        "DHL",
        12.5m);

    [Fact]
    public async Task Handle_persisteElEnvioYPublicaElEvento()
    {
        var handler = new CreateShipmentCommandHandler(_repository, _publisher);

        var id = await handler.Handle(ComandoValido(), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);

        await _repository.Received(1).AddAsync(
            Arg.Is<Shipment>(s => s.Id == id && s.Status == ShipmentStatus.Created),
            Arg.Any<CancellationToken>());

        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        // La clave es el id del envío: garantiza orden por partición en Kafka.
        await _publisher.Received(1).PublishAsync(
            id.ToString(),
            Arg.Is<ShipmentCreatedEvent>(e => e.ShipmentId == id && e.Carrier == "DHL"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_publicaDespuesDeGuardar()
    {
        var handler = new CreateShipmentCommandHandler(_repository, _publisher);

        await handler.Handle(ComandoValido(), CancellationToken.None);

        // Si se publicara antes del commit, un rollback dejaría a Mongo con un envío inexistente.
        Received.InOrder(() =>
        {
            _repository.SaveChangesAsync(Arg.Any<CancellationToken>());
            _publisher.PublishAsync(Arg.Any<string>(), Arg.Any<ShipmentCreatedEvent>(), Arg.Any<CancellationToken>());
        });
    }
}
