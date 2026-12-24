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

    /// <summary>Отзывы посетителей.</summary>
    public DbSet<CustomerReview> Reviews => this.Set<CustomerReview>();

    /// <summary>Фотографии отзывов.</summary>
    public DbSet<ReviewPhoto> ReviewPhotos => this.Set<ReviewPhoto>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutoSalonDbContext).Assembly);
    }
}
