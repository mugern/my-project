using Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>Конфигурация хранения сущности Sale.</summary>
internal sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> entity)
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
    }
}
