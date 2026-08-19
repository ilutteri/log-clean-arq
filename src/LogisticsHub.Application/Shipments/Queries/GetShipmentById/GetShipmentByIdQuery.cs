using LogisticsHub.Application.Shipments.Dtos;
using MediatR;

namespace LogisticsHub.Application.Shipments.Queries.GetShipmentById;

/// <summary>Devuelve el envío desde el read model, o null si todavía no se proyectó.</summary>
public sealed record GetShipmentByIdQuery(Guid Id) : IRequest<ShipmentDto?>;
