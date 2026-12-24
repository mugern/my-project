using Application.Catalog;
using Application.Persistence;
using Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>Запросы к каталогу автомобилей.</summary>
public sealed class VehicleRepository(AutoSalonDbContext context) : Repository<Vehicle>(context), IVehicleRepository
{
    public Task<Vehicle?> GetReadOnlyAsync(int id, CancellationToken cancellationToken) =>
        this.Entities.AsNoTracking().SingleOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Vehicle>> ListForManagerAsync(CancellationToken cancellationToken) =>
        await this.Entities.AsNoTracking().OrderBy(vehicle => vehicle.Status).ThenBy(vehicle => vehicle.Brand)
            .ThenBy(vehicle => vehicle.Model).ThenBy(vehicle => vehicle.Id).ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        this.Entities.AnyAsync(vehicle => vehicle.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Vehicle>> SearchAsync(VehicleCatalogFilter filter, CancellationToken cancellationToken)
    {
        if (!VehicleCatalogRules.IsValid(filter)) throw new ArgumentException("Некорректные параметры каталога.", nameof(filter));
        var query = this.Entities.AsNoTracking().Where(vehicle => vehicle.Status == VehicleStatus.Available);
        if (!string.IsNullOrWhiteSpace(filter.Search) || !string.IsNullOrWhiteSpace(filter.Brand))
        {
            // SQLite по умолчанию преобразует в верхний регистр только ASCII.
            if (this.Context.Database.GetDbConnection() is SqliteConnection sqlite)
                sqlite.CreateFunction<string, string>("upper", text => text.ToUpperInvariant(), isDeterministic: true);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.Trim().ToUpperInvariant();
                query = query.Where(vehicle => (vehicle.Brand + " " + vehicle.Model).ToUpper().Contains(search));
            }
            if (!string.IsNullOrWhiteSpace(filter.Brand))
            {
                var brand = filter.Brand.Trim().ToUpperInvariant();
                query = query.Where(vehicle => vehicle.Brand.ToUpper().Contains(brand));
            }
        }
        if (filter.PriceFrom is > 0) query = query.Where(vehicle => vehicle.PriceKopecks >= filter.PriceFrom * 100);
        if (filter.PriceTo is > 0) query = query.Where(vehicle => vehicle.PriceKopecks <= filter.PriceTo * 100);
        if (filter.YearFrom is > 1885) query = query.Where(vehicle => vehicle.Year >= filter.YearFrom);
        query = VehicleCatalogExpressions.FilterSpecifications(query, filter.Powertrain, filter.Drive, filter.Transmission,
            filter.DisplacementFrom, filter.DisplacementTo, filter.HorsepowerFrom, filter.HorsepowerTo);
        return await VehicleCatalogExpressions.Sort(query, filter.Sort).ToListAsync(cancellationToken);
    }
}
