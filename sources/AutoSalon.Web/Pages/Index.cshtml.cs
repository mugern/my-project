using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Pages;

public sealed class IndexModel(AutoSalonDbContext db, VehiclePhotoStorage photoStorage) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public long? PriceFrom { get; set; }
    [BindProperty(SupportsGet = true)] public long? PriceTo { get; set; }
    [BindProperty(SupportsGet = true)] public int? YearFrom { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "newest";
    public IReadOnlyList<Vehicle> Vehicles { get; private set; } = [];
    public int TotalCount { get; private set; }
    public IReadOnlyDictionary<int, string> PrimaryPhotoUrls { get; private set; } = new Dictionary<int, string>();
    public CatalogFilter Filter => new() { Search = Search, PriceFrom = PriceFrom, PriceTo = PriceTo, YearFrom = YearFrom, Sort = Sort };

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var query = db.Vehicles.AsNoTracking().Where(vehicle => vehicle.Status == VehicleStatus.Available);
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var value = Search.Trim();
            query = query.Where(vehicle => vehicle.Brand.Contains(value) || vehicle.Model.Contains(value));
        }
        if (PriceFrom is > 0) query = query.Where(vehicle => vehicle.PriceKopecks >= PriceFrom * 100);
        if (PriceTo is > 0) query = query.Where(vehicle => vehicle.PriceKopecks <= PriceTo * 100);
        if (YearFrom is > 1885) query = query.Where(vehicle => vehicle.Year >= YearFrom);
        query = Sort switch
        {
            "price-up" => query.OrderBy(vehicle => vehicle.PriceKopecks),
            "price-down" => query.OrderByDescending(vehicle => vehicle.PriceKopecks),
            _ => query.OrderByDescending(vehicle => vehicle.Year).ThenBy(vehicle => vehicle.PriceKopecks)
        };
        Vehicles = await query.ToListAsync(cancellationToken);
        PrimaryPhotoUrls = Vehicles.ToDictionary(vehicle => vehicle.Id, vehicle =>
            photoStorage.GetPhotoUrls(vehicle.Id).FirstOrDefault()
            ?? $"/images/cars/{(vehicle.Id is >= 1 and <= 6 ? vehicle.Id : 1)}.jpg");
        TotalCount = await db.Vehicles.AsNoTracking().CountAsync(vehicle => vehicle.Status == VehicleStatus.Available, cancellationToken);
    }
}
