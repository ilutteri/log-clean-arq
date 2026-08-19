using LogisticsHub.Application.Shipments.Dtos;
using MediatR;

namespace LogisticsHub.Application.Shipments.Commands.CreateShipment;

/// <summary>Da de alta un envío. Devuelve el id generado.</summary>
public sealed record CreateShipmentCommand(
    AddressDto Origin,
    AddressDto Destination,
    string Carrier,
    decimal WeightKg) : IRequest<Guid>;
