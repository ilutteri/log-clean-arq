using LogisticsHub.Application.Shipments.Dtos;
using MediatR;

namespace LogisticsHub.Application.Shipments.Queries.GetShipmentTracking;

/// <summary>Devuelve el historial de hitos del envío, del más viejo al más nuevo.</summary>
public sealed record GetShipmentTrackingQuery(Guid Id) : IRequest<IReadOnlyList<TrackingEventDto>>;
