using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Commands.UpdateShipmentStatus;
using LogisticsHub.Domain.Entities;
using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.Events;
using LogisticsHub.Domain.Exceptions;
using LogisticsHub.Domain.ValueObjects;
using NSubstitute;

namespace LogisticsHub.Application.Tests;

public class UpdateShipmentStatusCommandHandlerTests
{
    private readonly IShipmentRepository _repository = Substitute.For<IShipmentRepository>();
    private readonly IEventPublisher _publisher = Substitute.For<IEventPublisher>();

    private static Shipment CrearEnvio() => Shipment.Create(
        new Address("Av. Corrientes 1000", "Buenos Aires", "AR", "C1043"),
        new Address("Rua Augusta 500", "Sao Paulo", "BR", "01304"),
        "DHL",
        12.5m);

    [Fact]
    public async Task Handle_conTransicionValida_guardaYPublicaElCambio()
    {
        var envio = CrearEnvio();
        _repository.GetByIdAsync(envio.Id, Arg.Any<CancellationToken>()).Returns(envio);

        var handler = new UpdateShipmentStatusCommandHandler(_repository, _publisher);

        await handler.Handle(
            new UpdateShipmentStatusCommand(envio.Id, ShipmentStatus.PickedUp, "Hub Buenos Aires"),
            CancellationToken.None);

        Assert.Equal(ShipmentStatus.PickedUp, envio.Status);
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        await _publisher.Received(1).PublishAsync(
            envio.Id.ToString(),
            Arg.Is<ShipmentStatusChangedEvent>(e =>
                e.ShipmentId == envio.Id &&
                e.Status == ShipmentStatus.PickedUp &&
                e.Location == "Hub Buenos Aires"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_siElEnvioNoExiste_lanzaYNoPublica()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Shipment?)null);

        var handler = new UpdateShipmentStatusCommandHandler(_repository, _publisher);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(
            new UpdateShipmentStatusCommand(Guid.NewGuid(), ShipmentStatus.PickedUp, "Hub"),
            CancellationToken.None));

        await _publisher.DidNotReceiveWithAnyArgs()
            .PublishAsync(default!, default(ShipmentStatusChangedEvent)!, default);
    }

    [Fact]
    public async Task Handle_conTransicionInvalida_noGuardaNiPublica()
    {
        var envio = CrearEnvio();
        _repository.GetByIdAsync(envio.Id, Arg.Any<CancellationToken>()).Returns(envio);

        var handler = new UpdateShipmentStatusCommandHandler(_repository, _publisher);

        await Assert.ThrowsAsync<InvalidShipmentTransitionException>(() => handler.Handle(
            new UpdateShipmentStatusCommand(envio.Id, ShipmentStatus.Delivered, "Sao Paulo"),
            CancellationToken.None));

        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisher.DidNotReceiveWithAnyArgs()
            .PublishAsync(default!, default(ShipmentStatusChangedEvent)!, default);
    }
}
