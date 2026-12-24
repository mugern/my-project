using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности Vehicle.</summary>
internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> entity)
    {
        entity.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Vehicles_PriceKopecks_Positive", "\"PriceKopecks\" > 0");
            table.HasCheckConstraint("CK_Vehicles_EngineDisplacementCc_Range", "\"EngineDisplacementCc\" IS NULL OR \"EngineDisplacementCc\" BETWEEN 50 AND 30000");
            table.HasCheckConstraint("CK_Vehicles_Horsepower_Range", "\"Horsepower\" IS NULL OR \"Horsepower\" BETWEEN 1 AND 10000");
            table.HasCheckConstraint("CK_Vehicles_Powertrain_Range", "\"Powertrain\" BETWEEN 0 AND 8");
            table.HasCheckConstraint("CK_Vehicles_Drive_Range", "\"Drive\" BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_Vehicles_Transmission_Range", "\"Transmission\" BETWEEN 0 AND 6");
            table.HasCheckConstraint("CK_Vehicles_Description_Length", "\"Description\" IS NULL OR length(\"Description\") <= 2000");
        });
        entity.HasKey(vehicle => vehicle.Id);
        entity.HasIndex(vehicle => vehicle.Vin).IsUnique();
        entity.Property(vehicle => vehicle.Vin).HasMaxLength(17).IsRequired();
        entity.Property(vehicle => vehicle.Brand).HasMaxLength(80).IsRequired();
        entity.Property(vehicle => vehicle.Model).HasMaxLength(120).IsRequired();
        entity.Property(vehicle => vehicle.Description).HasMaxLength(2000);
        entity.Property(vehicle => vehicle.PriceKopecks).IsRequired();
        entity.Property(vehicle => vehicle.Powertrain).HasDefaultValue(PowertrainType.None);
        entity.Property(vehicle => vehicle.Drive).HasDefaultValue(DrivetrainType.None);
        entity.Property(vehicle => vehicle.Transmission).HasDefaultValue(TransmissionType.None);
        entity.HasIndex(vehicle => vehicle.Powertrain);
        entity.HasIndex(vehicle => vehicle.Drive);
        entity.HasIndex(vehicle => vehicle.Transmission);
        entity.HasIndex(vehicle => vehicle.EngineDisplacementCc);
        entity.HasIndex(vehicle => vehicle.Horsepower);
        entity.Property(vehicle => vehicle.Status).HasConversion<string>().HasMaxLength(20);
        entity.Property(vehicle => vehicle.Version).IsConcurrencyToken();
    }
}
