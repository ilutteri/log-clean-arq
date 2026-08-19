using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using MediatR;

namespace LogisticsHub.Application.Shipments.Queries.GetShipmentById;

/// <summary>
/// Lee de Mongo, no de SQL: las consultas van siempre contra el read model.
/// </summary>
public sealed class GetShipmentByIdQueryHandler : IRequestHandler<GetShipmentByIdQuery, ShipmentDto?>
{
    private readonly IShipmentReadStore _readStore;

    public GetShipmentByIdQueryHandler(IShipmentReadStore readStore) => _readStore = readStore;

    public Task<ShipmentDto?> Handle(GetShipmentByIdQuery request, CancellationToken cancellationToken) =>
        _readStore.GetAsync(request.Id, cancellationToken);
}
