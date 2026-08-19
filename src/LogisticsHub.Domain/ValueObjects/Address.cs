namespace LogisticsHub.Domain.ValueObjects;

/// <summary>
/// Dirección de origen o destino. Es un value object: no tiene identidad propia
/// y se compara por sus valores, por eso se modela como record.
/// </summary>
public sealed record Address(string Street, string City, string Country, string PostalCode)
{
    /// <summary>Representación corta para logs y eventos de tracking.</summary>
    public override string ToString() => $"{City}, {Country}";
}
