using LogisticsHub.Domain.Entities;
using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.Exceptions;
using LogisticsHub.Domain.ValueObjects;

namespace LogisticsHub.Application.Tests;

/// <summary>Reglas del agregado: acá se verifica la máquina de estados.</summary>
public class ShipmentTests
{
    private static Shipment CrearEnvio() => Shipment.Create(
        new Address("Av. Corrientes 1000", "Buenos Aires", "AR", "C1043"),
        new Address("Rua Augusta 500", "Sao Paulo", "BR", "01304"),
        "DHL",
        12.5m);

    [Fact]
    public void Create_naceEnEstadoCreatedConTrackingNumberYPrimerHito()
    {
        var envio = CrearEnvio();

        Assert.Equal(ShipmentStatus.Created, envio.Status);
        Assert.StartsWith("LG-", envio.TrackingNumber);
        Assert.Single(envio.TrackingHistory);
        Assert.Equal(ShipmentStatus.Created, envio.TrackingHistory.Single().Status);
    }

    [Fact]
    public void ChangeStatus_conTransicionValida_avanzaYAgregaHito()
    {
        var envio = CrearEnvio();

        envio.ChangeStatus(ShipmentStatus.PickedUp, "Hub Buenos Aires");

        Assert.Equal(ShipmentStatus.PickedUp, envio.Status);
        Assert.Equal(2, envio.TrackingHistory.Count);
        Assert.Equal("Hub Buenos Aires", envio.TrackingHistory.Last().Location);
    }

    [Fact]
    public void ChangeStatus_salteandoEstados_lanzaYNoModificaElEnvio()
    {
        var envio = CrearEnvio();

        // Created -> Delivered no está en la tabla de transiciones.
        Assert.Throws<InvalidShipmentTransitionException>(
            () => envio.ChangeStatus(ShipmentStatus.Delivered, "Sao Paulo"));

        Assert.Equal(ShipmentStatus.Created, envio.Status);
        Assert.Single(envio.TrackingHistory);
    }

    [Fact]
    public void ChangeStatus_desdeUnEstadoTerminal_lanza()
    {
        var envio = CrearEnvio();
        envio.ChangeStatus(ShipmentStatus.Failed, "Hub Buenos Aires");

        Assert.Throws<InvalidShipmentTransitionException>(
            () => envio.ChangeStatus(ShipmentStatus.InTransit, "Ruta 9"));
    }
}
