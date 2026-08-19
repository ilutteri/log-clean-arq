namespace LogisticsHub.Application.Shipments.Dtos;

/// <summary>Dirección tal como entra por la API y sale del read model.</summary>
public sealed record AddressDto(string Street, string City, string Country, string PostalCode);
