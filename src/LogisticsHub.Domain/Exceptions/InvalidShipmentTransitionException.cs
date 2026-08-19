using LogisticsHub.Domain.Enums;

namespace LogisticsHub.Domain.Exceptions;

/// <summary>
/// Se lanza cuando se intenta mover un envío a un estado que la máquina de
/// estados no permite desde el estado actual. La capa de API la traduce a HTTP 409.
/// </summary>
public sealed class InvalidShipmentTransitionException : Exception
{
    public ShipmentStatus From { get; }
    public ShipmentStatus To { get; }

    public InvalidShipmentTransitionException(ShipmentStatus from, ShipmentStatus to)
        : base($"No se puede pasar el envío del estado '{from}' al estado '{to}'.")
    {
        From = from;
        To = to;
    }
}
