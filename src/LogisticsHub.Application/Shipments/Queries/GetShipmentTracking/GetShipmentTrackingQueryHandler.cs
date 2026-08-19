using LogisticsHub.Application.Interfaces;
using LogisticsHub.Application.Shipments.Dtos;
using MediatR;

namespace LogisticsHub.Application.Shipments.Queries.GetShipmentTracking;

public sealed class GetShipmentTrackingQueryHandler
    : IRequestHandler<GetShipmentTrackingQuery, IReadOnlyList<TrackingEventDto>>
{
    private readonly IShipmentReadStore _readStore;

    public GetShipmentTrackingQueryHandler(IShipmentReadStore readStore) => _readStore = readStore;

    public Task<IReadOnlyList<TrackingEventDto>> Handle(
        GetShipmentTrackingQuery request,
        CancellationToken cancellationToken) =>
        _readStore.GetTrackingAsync(request.Id, cancellationToken);
}
