using LogisticsHub.Domain.Enums;
using LogisticsHub.Domain.Exceptions;
using LogisticsHub.Domain.ValueObjects;

namespace LogisticsHub.Domain.Entities;

/// <summary>
/// Raíz de agregado. Concentra las reglas del envío: nadie puede cambiarle el
/// estado ni tocarle el historial sin pasar por <see cref="ChangeStatus"/>.
/// </summary>
public sealed class Shipment
{
    /// <summary>
    /// Máquina de estados del envío. Delivered y Failed son terminales:
    /// no figuran como clave, por lo que no admiten ninguna salida.
    /// </summary>
    private static readonly IReadOnlyDictionary<ShipmentStatus, ShipmentStatus[]> TransicionesPermitidas =
        new Dictionary<ShipmentStatus, ShipmentStatus[]>
        {
            [ShipmentStatus.Created]        = [ShipmentStatus.PickedUp, ShipmentStatus.Failed],
            [ShipmentStatus.PickedUp]       = [ShipmentStatus.InTransit, ShipmentStatus.Failed],
            [ShipmentStatus.InTransit]      = [ShipmentStatus.OutForDelivery, ShipmentStatus.Failed],
            [ShipmentStatus.OutForDelivery] = [ShipmentStatus.Delivered, ShipmentStatus.Failed]
        };

    private readonly List<TrackingEvent> _trackingHistory = [];

    public Guid Id { get; private set; }
    public string TrackingNumber { get; private set; } = string.Empty;
    public Address Origin { get; private set; } = null!;
    public Address Destination { get; private set; } = null!;
    public string Carrier { get; private set; } = string.Empty;
    public ShipmentStatus Status { get; private set; }
    public decimal WeightKg { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>Historial de hitos, en solo lectura hacia afuera del agregado.</summary>
    public IReadOnlyCollection<TrackingEvent> TrackingHistory => _trackingHistory.AsReadOnly();

    // Constructor sin parámetros requerido por EF Core para materializar la entidad.
    private Shipment() { }

    /// <summary>
    /// Única forma de dar de alta un envío. Nace en estado Created y con su
    /// primer hito de tracking ya cargado.
    /// </summary>
    public static Shipment Create(Address origin, Address destination, string carrier, decimal weightKg)
    {
        var ahora = DateTime.UtcNow;

        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            TrackingNumber = GenerarTrackingNumber(ahora),
            Origin = origin,
            Destination = destination,
            Carrier = carrier,
            Status = ShipmentStatus.Created,
            WeightKg = weightKg,
            CreatedAt = ahora,
            UpdatedAt = ahora
        };

        shipment._trackingHistory.Add(new TrackingEvent(ShipmentStatus.Created, origin.ToString(), ahora));
        return shipment;
    }

    /// <summary>
    /// Avanza el envío al siguiente estado y deja el hito correspondiente en el historial.
    /// </summary>
    /// <exception cref="InvalidShipmentTransitionException">Si la transición no está permitida.</exception>
    public void ChangeStatus(ShipmentStatus nuevoEstado, string ubicacion, DateTime? ocurridoEn = null)
    {
        if (!PuedeTransicionarA(nuevoEstado))
            throw new InvalidShipmentTransitionException(Status, nuevoEstado);

        var momento = ocurridoEn ?? DateTime.UtcNow;

        Status = nuevoEstado;
        UpdatedAt = momento;
        _trackingHistory.Add(new TrackingEvent(nuevoEstado, ubicacion, momento));
    }

    /// <summary>Consulta si la transición es válida, sin aplicarla.</summary>
    public bool PuedeTransicionarA(ShipmentStatus nuevoEstado) =>
        TransicionesPermitidas.TryGetValue(Status, out var permitidos) && permitidos.Contains(nuevoEstado);

    // Formato LG-{fecha}-{8 hex}. Suficiente para evitar colisiones en este dominio.
    // ponytail: sin secuencia centralizada. Si hiciera falta un número correlativo
    // por transportista, la generación se mueve a un servicio de dominio con acceso al store.
    private static string GenerarTrackingNumber(DateTime fecha) =>
        $"LG-{fecha:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
