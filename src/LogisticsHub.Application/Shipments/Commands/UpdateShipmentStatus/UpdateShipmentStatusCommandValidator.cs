using FluentValidation;

namespace LogisticsHub.Application.Shipments.Commands.UpdateShipmentStatus;

public sealed class UpdateShipmentStatusCommandValidator : AbstractValidator<UpdateShipmentStatusCommand>
{
    public UpdateShipmentStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El id del envío es obligatorio.");

        // Solo valida que el valor exista en el enum. Si la transición es legal o no
        // lo decide el agregado, que es donde vive esa regla de negocio.
        RuleFor(x => x.Status).IsInEnum().WithMessage("El estado indicado no es válido.");

        RuleFor(x => x.Location)
            .NotEmpty().WithMessage("La ubicación del hito es obligatoria.")
            .MaximumLength(200).WithMessage("La ubicación no puede superar los 200 caracteres.");
    }
}
