namespace LogisticsHub.Domain.Enums;

/// <summary>
/// Estados posibles de un envío dentro de la red logística.
/// </summary>
public enum ShipmentStatus
{
    /// <summary>El envío fue registrado pero todavía no lo retiró el transportista.</summary>
    Created = 0,

    /// <summary>El transportista retiró el paquete del origen.</summary>
    PickedUp = 1,

    /// <summary>El paquete viaja entre centros de distribución.</summary>
    InTransit = 2,

    /// <summary>El paquete salió a reparto hacia el destinatario final.</summary>
    OutForDelivery = 3,

    /// <summary>Entregado. Estado terminal.</summary>
    Delivered = 4,

    /// <summary>Entrega fallida (rechazo, extravío, daño). Estado terminal.</summary>
    Failed = 5
}
