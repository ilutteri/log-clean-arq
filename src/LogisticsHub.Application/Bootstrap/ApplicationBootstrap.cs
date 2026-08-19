using System.Reflection;
using FluentValidation;
using LogisticsHub.Application.Behaviors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LogisticsHub.Application.Bootstrap;

/// <summary>
/// Registro de dependencias de la capa de aplicación: mediador, validadores y
/// pipeline. No conoce ninguna implementación concreta de sus interfaces.
/// </summary>
public static class ApplicationBootstrap
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Descubre por reflexión todos los IRequestHandler de la capa.
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // Ídem para los AbstractValidator<T>.
        services.AddValidatorsFromAssembly(assembly);

        // Único behavior del pipeline: validar antes de ejecutar el handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
