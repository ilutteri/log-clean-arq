using LogisticsHub.Application.Shipments.Commands.CreateShipment;
using LogisticsHub.Application.Shipments.Commands.UpdateShipmentStatus;
using LogisticsHub.Application.Shipments.Dtos;
using LogisticsHub.Application.Shipments.Queries.GetShipmentById;
using LogisticsHub.Application.Shipments.Queries.GetShipmentTracking;
using LogisticsHub.Domain.Enums;
using MediatR;

namespace LogisticsHub.Api.Endpoints;

/// <summary>
/// La capa de API solo expone endpoints: cada uno arma el mensaje y lo manda al
/// mediador. No hay lógica de negocio ni acceso a datos en este archivo.
/// </summary>
public static class ShipmentEndpoints
{
    public static IEndpointRouteBuilder MapShipmentEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/shipments").WithTags("Shipments");

        grupo.MapPost("/", async (CreateShipmentCommand comando, ISender sender, CancellationToken ct) =>
            {
                var id = await sender.Send(comando, ct);
                return Results.Created($"/shipments/{id}", new { id });
            })
            .WithName("CreateShipment")
            .WithSummary("Registra un envío nuevo")
            .Produces(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        grupo.MapPatch("/{id:guid}/status", async (
                Guid id, UpdateShipmentStatusRequest request, ISender sender, CancellationToken ct) =>
            {
                await sender.Send(new UpdateShipmentStatusCommand(id, request.Status, request.Location), ct);
                return Results.NoContent();
            })
            .WithName("UpdateShipmentStatus")
            .WithSummary("Avanza el envío al siguiente estado")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        grupo.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            {
                var shipment = await sender.Send(new GetShipmentByIdQuery(id), ct);
                return shipment is null ? Results.NotFound() : Results.Ok(shipment);
            })
            .WithName("GetShipmentById")
            .WithSummary("Consulta un envío en el read model")
            .Produces<ShipmentDto>()
            .Produces(StatusCodes.Status404NotFound);

        grupo.MapGet("/{id:guid}/tracking", async (Guid id, ISender sender, CancellationToken ct) =>
                Results.Ok(await sender.Send(new GetShipmentTrackingQuery(id), ct)))
            .WithName("GetShipmentTracking")
            .WithSummary("Consulta el historial de hitos del envío")
            .Produces<IReadOnlyList<TrackingEventDto>>();

        return app;
    }

    /// <summary>El id viaja en la ruta, así que el cuerpo solo trae el resto del comando.</summary>
    public sealed record UpdateShipmentStatusRequest(ShipmentStatus Status, string Location);
}
