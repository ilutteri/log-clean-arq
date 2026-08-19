using FluentValidation.TestHelper;
using LogisticsHub.Application.Shipments.Commands.CreateShipment;
using LogisticsHub.Application.Shipments.Dtos;

namespace LogisticsHub.Application.Tests;

/// <summary>Validación de entrada: lo que nunca debería llegar al handler.</summary>
public class CreateShipmentCommandValidatorTests
{
    private readonly CreateShipmentCommandValidator _validator = new();

    private static CreateShipmentCommand ComandoValido() => new(
        new AddressDto("Av. Corrientes 1000", "Buenos Aires", "AR", "C1043"),
        new AddressDto("Rua Augusta 500", "Sao Paulo", "BR", "01304"),
        "DHL",
        12.5m);

    [Fact]
    public void ComandoValido_pasaSinErrores()
    {
        _validator.TestValidate(ComandoValido()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(30_001)]
    public void PesoFueraDeRango_falla(decimal peso)
    {
        var comando = ComandoValido() with { WeightKg = peso };

        _validator.TestValidate(comando).ShouldHaveValidationErrorFor(c => c.WeightKg);
    }

    [Fact]
    public void TransportistaVacio_falla()
    {
        var comando = ComandoValido() with { Carrier = "" };

        _validator.TestValidate(comando).ShouldHaveValidationErrorFor(c => c.Carrier);
    }

    [Fact]
    public void PaisQueNoEsCodigoIso_falla()
    {
        var comando = ComandoValido() with
        {
            Destination = new AddressDto("Rua Augusta 500", "Sao Paulo", "Brasil", "01304")
        };

        _validator.TestValidate(comando).ShouldHaveValidationErrorFor(c => c.Destination.Country);
    }
}
