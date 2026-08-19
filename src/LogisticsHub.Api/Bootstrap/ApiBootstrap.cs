using System.Text.Json.Serialization;
using FluentValidation;
using LogisticsHub.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LogisticsHub.Api.Bootstrap;

/// <summary>
/// Servicios y pipeline propios de la capa de API: documentación y traducción de
/// excepciones a códigos HTTP.
/// </summary>
public static class ApiBootstrap
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        // Los enums entran y salen como texto, igual que en Kafka y en Mongo:
        // el cliente manda "PickedUp", no un 1 que hay que ir a buscar al enum.
        services.ConfigureHttpJsonOptions(opciones =>
            opciones.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddProblemDetails();
        return services;
    }

    /// <summary>
    /// Único lugar donde se decide qué código HTTP corresponde a cada excepción.
    /// Las reglas de negocio lanzan; la API traduce.
    /// </summary>
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseExceptionHandler(builder => builder.Run(async context =>
        {
            var excepcion = context.Features.Get<IExceptionHandlerFeature>()?.Error;

            var problema = excepcion switch
            {
                // Falló FluentValidation: se devuelven los errores agrupados por campo.
                ValidationException validacion => new ValidationProblemDetails(
                    validacion.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "La solicitud tiene errores de validación."
                },

                // Transición de estado no permitida por el dominio.
                InvalidShipmentTransitionException transicion => new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Transición de estado inválida.",
                    Detail = transicion.Message
                },

                KeyNotFoundException noEncontrado => new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Recurso no encontrado.",
                    Detail = noEncontrado.Message
                },

                _ => new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Error inesperado.",
                    // El detalle real queda en los logs, no se expone al cliente.
                    Detail = "Ocurrió un error procesando la solicitud."
                }
            };

            context.Response.StatusCode = problema.Status!.Value;
            await context.Response.WriteAsJsonAsync(problema, problema.GetType());
        }));

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
