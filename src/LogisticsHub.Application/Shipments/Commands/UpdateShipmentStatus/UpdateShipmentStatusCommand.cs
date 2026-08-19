using LogisticsHub.Domain.Enums;
using MediatR;

namespace LogisticsHub.Application.Shipments.Commands.UpdateShipmentStatus;

/// <summary>Avanza el envío al siguiente estado y registra el hito de tracking.</summary>
public sealed record UpdateShipmentStatusCommand(
    Guid Id,
    ShipmentStatus Status,
    string Location) : IRequest;
