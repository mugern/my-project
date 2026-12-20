using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Infrastructure;

/// <summary>Хранилище сущностей автосалона.</summary>
public sealed class AutoSalonDbContext(DbContextOptions<AutoSalonDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    /// <summary>Получает автомобили автосалона.</summary>
    public DbSet<Vehicle> Vehicles => this.Set<Vehicle>();

    /// <summary>Получает обращения покупателей.</summary>
    public DbSet<PurchaseRequest> PurchaseRequests => this.Set<PurchaseRequest>();

    /// <summary>Получает оформленные продажи.</summary>
    public DbSet<Sale> Sales => this.Set<Sale>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Vehicles_PriceKopecks_Positive", "\"PriceKopecks\" > 0");
                table.HasCheckConstraint("CK_Vehicles_EngineDisplacementCc_Range", "\"EngineDisplacementCc\" IS NULL OR \"EngineDisplacementCc\" BETWEEN 50 AND 30000");
                table.HasCheckConstraint("CK_Vehicles_Powertrain_Range", "\"Powertrain\" BETWEEN 0 AND 8");
                table.HasCheckConstraint("CK_Vehicles_Drive_Range", "\"Drive\" BETWEEN 0 AND 4");
                table.HasCheckConstraint("CK_Vehicles_Transmission_Range", "\"Transmission\" BETWEEN 0 AND 6");
            });
            entity.HasKey(vehicle => vehicle.Id);
            entity.HasIndex(vehicle => vehicle.Vin).IsUnique();
            entity.Property(vehicle => vehicle.Vin).HasMaxLength(17).IsRequired();
            entity.Property(vehicle => vehicle.Brand).HasMaxLength(80).IsRequired();
            entity.Property(vehicle => vehicle.Model).HasMaxLength(120).IsRequired();
            entity.Property(vehicle => vehicle.PriceKopecks).IsRequired();
            entity.Property(vehicle => vehicle.Powertrain).HasDefaultValue(PowertrainType.None);
            entity.Property(vehicle => vehicle.Drive).HasDefaultValue(DrivetrainType.None);
            entity.Property(vehicle => vehicle.Transmission).HasDefaultValue(TransmissionType.None);
            entity.HasIndex(vehicle => vehicle.Powertrain);
            entity.HasIndex(vehicle => vehicle.Drive);
            entity.HasIndex(vehicle => vehicle.Transmission);
            entity.HasIndex(vehicle => vehicle.EngineDisplacementCc);
            entity.Property(vehicle => vehicle.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(vehicle => vehicle.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<PurchaseRequest>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_PurchaseRequests_AgreedPriceKopecks_Positive", "\"AgreedPriceKopecks\" IS NULL OR \"AgreedPriceKopecks\" > 0"));
            entity.HasKey(request => request.Id);
            entity.Property(request => request.CreatedAtUtc).IsRequired();
            entity.Property(request => request.AgreedPriceKopecks);
            entity.Property(request => request.CustomerName).HasMaxLength(160).IsRequired();
            entity.Property(request => request.CustomerPhone).HasMaxLength(40).IsRequired();
            entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(request => request.Vehicle)
                .WithMany(vehicle => vehicle.PurchaseRequests)
                .HasForeignKey(request => request.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(request => request.VehicleId)
                .IsUnique()
                .HasFilter("\"Status\" = 'Confirmed'");
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_Sales_AmountKopecks_Positive", "\"AmountKopecks\" > 0"));
            entity.HasKey(sale => sale.Id);
            entity.HasIndex(sale => sale.VehicleId).IsUnique();
            entity.HasIndex(sale => sale.PurchaseRequestId).IsUnique();
            entity.Property(sale => sale.ManagerId).HasMaxLength(450).IsRequired();
            entity.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(sale => sale.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(sale => sale.Vehicle)
                .WithMany()
                .HasForeignKey(sale => sale.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(sale => sale.PurchaseRequest)
                .WithOne()
                .HasForeignKey<Sale>(sale => sale.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
