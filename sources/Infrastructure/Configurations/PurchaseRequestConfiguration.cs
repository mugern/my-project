using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности PurchaseRequest.</summary>
internal sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> entity)
    {
        entity.ToTable(table => table.HasCheckConstraint("CK_PurchaseRequests_AgreedPriceKopecks_Positive", "\"AgreedPriceKopecks\" IS NULL OR \"AgreedPriceKopecks\" > 0"));
        entity.HasKey(request => request.Id);
        entity.Property(request => request.CreatedAtUtc).IsRequired();
        entity.Property(request => request.AgreedPriceKopecks);
        entity.Property(request => request.CustomerName).HasMaxLength(160).IsRequired();
        entity.Property(request => request.CustomerPhone).HasMaxLength(40).IsRequired();
        entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
        entity.Property(request => request.Version).IsConcurrencyToken();
        entity.HasOne(request => request.Vehicle)
            .WithMany(vehicle => vehicle.PurchaseRequests)
            .HasForeignKey(request => request.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(request => request.VehicleId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Confirmed'");
    }
}
