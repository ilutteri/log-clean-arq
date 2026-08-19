using FluentValidation;

namespace LogisticsHub.Application.Shipments.Commands.CreateShipment;

public sealed class CreateShipmentCommandValidator : AbstractValidator<CreateShipmentCommand>
{
    public CreateShipmentCommandValidator()
    {
        RuleFor(x => x.Origin).NotNull().WithMessage("El origen es obligatorio.")
            .DependentRules(() =>
            {
                RuleFor(x => x.Origin.City).NotEmpty().WithMessage("La ciudad de origen es obligatoria.");
                RuleFor(x => x.Origin.Country).NotEmpty().WithMessage("El país de origen es obligatorio.")
                    .Length(2).WithMessage("El país de origen debe ser un código ISO de 2 letras.");
            });

        RuleFor(x => x.Destination).NotNull().WithMessage("El destino es obligatorio.")
            .DependentRules(() =>
            {
                RuleFor(x => x.Destination.City).NotEmpty().WithMessage("La ciudad de destino es obligatoria.");
                RuleFor(x => x.Destination.Country).NotEmpty().WithMessage("El país de destino es obligatorio.")
                    .Length(2).WithMessage("El país de destino debe ser un código ISO de 2 letras.");
            });

        RuleFor(x => x.Carrier)
            .NotEmpty().WithMessage("El transportista es obligatorio.")
            .MaximumLength(50).WithMessage("El transportista no puede superar los 50 caracteres.");

        // Límite alto pero finito: por encima de 30 toneladas ya no es paquetería.
        RuleFor(x => x.WeightKg)
            .GreaterThan(0).WithMessage("El peso debe ser mayor a cero.")
            .LessThanOrEqualTo(30_000).WithMessage("El peso no puede superar los 30.000 kg.");
    }
}
