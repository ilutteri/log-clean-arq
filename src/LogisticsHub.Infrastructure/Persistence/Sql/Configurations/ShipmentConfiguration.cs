using LogisticsHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogisticsHub.Infrastructure.Persistence.Sql.Configurations;

/// <summary>
/// Mapeo del agregado. Toda la configuración de persistencia vive acá para que
/// el dominio no tenga atributos ni dependencias de EF.
/// </summary>
public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TrackingNumber).IsRequired().HasMaxLength(30);
        builder.HasIndex(s => s.TrackingNumber).IsUnique();

        builder.Property(s => s.Carrier).IsRequired().HasMaxLength(50);

        // El estado se guarda como texto: legible en la base y estable si el enum se reordena.
        builder.Property(s => s.Status).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.Property(s => s.WeightKg).HasPrecision(10, 2);
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        // Origin y Destination son value objects: se aplanan en columnas de la misma tabla.
        builder.OwnsOne(s => s.Origin, direccion =>
        {
            direccion.Property(d => d.Street).HasColumnName("OriginStreet").HasMaxLength(200);
            direccion.Property(d => d.City).HasColumnName("OriginCity").IsRequired().HasMaxLength(100);
            direccion.Property(d => d.Country).HasColumnName("OriginCountry").IsRequired().HasMaxLength(2);
            direccion.Property(d => d.PostalCode).HasColumnName("OriginPostalCode").HasMaxLength(20);
        });

        builder.OwnsOne(s => s.Destination, direccion =>
        {
            direccion.Property(d => d.Street).HasColumnName("DestinationStreet").HasMaxLength(200);
            direccion.Property(d => d.City).HasColumnName("DestinationCity").IsRequired().HasMaxLength(100);
            direccion.Property(d => d.Country).HasColumnName("DestinationCountry").IsRequired().HasMaxLength(2);
            direccion.Property(d => d.PostalCode).HasColumnName("DestinationPostalCode").HasMaxLength(20);
        });

        // El historial es parte del agregado: tabla propia, pero sin DbSet ni acceso independiente.
        builder.OwnsMany(s => s.TrackingHistory, hito =>
        {
            hito.ToTable("TrackingEvents");
            hito.WithOwner().HasForeignKey("ShipmentId");
            hito.HasKey(h => h.Id);

            // ValueGeneratedNever es obligatorio: el Guid lo asigna el dominio, no la base.
            // Sin esto EF asume clave generada al insertar, ve el valor ya cargado y
            // decide que la fila existe, emitiendo UPDATE en lugar de INSERT.
            hito.Property(h => h.Id).ValueGeneratedNever();
            hito.Property(h => h.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
            hito.Property(h => h.Location).IsRequired().HasMaxLength(200);
            hito.Property(h => h.OccurredAt).IsRequired();
        });

        // El campo respaldo se lee directo: la propiedad pública es solo lectura.
        builder.Navigation(s => s.TrackingHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
