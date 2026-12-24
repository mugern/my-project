using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности Vehicle.</summary>
internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> entity)
    {
        entity.ToTable(table => table.HasCheckConstraint("CK_Vehicles_PriceKopecks_Positive", "\"PriceKopecks\" > 0"));
        entity.HasKey(vehicle => vehicle.Id);
        entity.HasIndex(vehicle => vehicle.Vin).IsUnique();
        entity.Property(vehicle => vehicle.Vin).HasMaxLength(17).IsRequired();
        entity.Property(vehicle => vehicle.Brand).HasMaxLength(80).IsRequired();
        entity.Property(vehicle => vehicle.Model).HasMaxLength(120).IsRequired();
        entity.Property(vehicle => vehicle.PriceKopecks).IsRequired();
        entity.Property(vehicle => vehicle.Status).HasConversion<string>().HasMaxLength(20);
        entity.Property(vehicle => vehicle.Version).IsConcurrencyToken();
    }
}
