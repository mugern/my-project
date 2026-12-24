using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

/// <summary>Хранилище сущностей автосалона.</summary>
public sealed class AutoSalonDbContext(DbContextOptions<AutoSalonDbContext> options) : DbContext(options)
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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutoSalonDbContext).Assembly);
    }
}
