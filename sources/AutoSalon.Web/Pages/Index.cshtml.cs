using AutoSalon.Web.Models;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Pages;

public sealed class IndexModel(AutoSalonDbContext db, VehiclePhotoStorage photoStorage, ReviewDevice reviewDevice, ReviewReader reviews) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public long? PriceFrom { get; set; }
    [BindProperty(SupportsGet = true)] public long? PriceTo { get; set; }
    [BindProperty(SupportsGet = true)] public int? YearFrom { get; set; }
    [BindProperty(SupportsGet = true)] public PowertrainType? Powertrain { get; set; }
    [BindProperty(SupportsGet = true)] public DrivetrainType? Drive { get; set; }
    [BindProperty(SupportsGet = true)] public TransmissionType? Transmission { get; set; }
    [BindProperty(SupportsGet = true)] public int? DisplacementFrom { get; set; }
    [BindProperty(SupportsGet = true)] public int? DisplacementTo { get; set; }
    [BindProperty(SupportsGet = true)] public int? HorsepowerFrom { get; set; }
    [BindProperty(SupportsGet = true)] public int? HorsepowerTo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; } = "newest";
    public IReadOnlyList<Vehicle> Vehicles { get; private set; } = [];
    public int TotalCount { get; private set; }
    public ReviewSection Reviews { get; private set; } = ReviewSection.Empty;
    public IReadOnlyDictionary<int, string> PrimaryPhotoUrls { get; private set; } = new Dictionary<int, string>();
    public CatalogFilter Filter => new() { Search = Search, PriceFrom = PriceFrom, PriceTo = PriceTo, YearFrom = YearFrom, Sort = Sort ?? "newest" };
    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || PriceFrom.HasValue || PriceTo.HasValue || YearFrom.HasValue ||
        Powertrain.HasValue || Drive.HasValue || Transmission.HasValue || DisplacementFrom.HasValue || DisplacementTo.HasValue ||
        HorsepowerFrom.HasValue || HorsepowerTo.HasValue || Sort != "newest";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var deviceHash = reviewDevice.GetOrCreate(this.HttpContext);
        _ = int.TryParse(this.Request.Query["reviewPage"], out var reviewPage);
        this.Reviews = await reviews.ReadAsync(deviceHash, Math.Max(1, reviewPage), cancellationToken);
        Sort ??= "newest";
        var query = db.Vehicles.AsNoTracking().Where(vehicle => vehicle.Status == VehicleStatus.Available);
        if (!ModelState.IsValid || !VehicleCatalogQuery.ValidSpecifications(Powertrain, Drive, Transmission, DisplacementFrom, DisplacementTo, HorsepowerFrom, HorsepowerTo))
        {
            TempData["Notice"] = "Проверьте технические характеристики и диапазоны объёма и мощности.";
            return;
        }
        if (PriceFrom is < 0 or > 1_000_000_000 || PriceTo is < 0 or > 1_000_000_000 || PriceFrom > PriceTo)
        {
            TempData["Notice"] = "Укажите диапазон от 0 до 1 000 000 000 ₽. Начальная цена не должна превышать конечную.";
            return;
        }
        if (!string.IsNullOrWhiteSpace(Search))
        {
            // Встроенная функция upper в SQLite поддерживает только ASCII.
            if (db.Database.GetDbConnection() is Microsoft.Data.Sqlite.SqliteConnection sqlite)
            {
                sqlite.CreateFunction<string, string>("upper", text => text.ToUpperInvariant(), isDeterministic: true);
            }
            var value = Search.Trim().ToUpperInvariant();
            query = query.Where(vehicle => (vehicle.Brand + " " + vehicle.Model).ToUpper().Contains(value));
        }
        if (PriceFrom is > 0) query = query.Where(vehicle => vehicle.PriceKopecks >= PriceFrom * 100);
        if (PriceTo is > 0) query = query.Where(vehicle => vehicle.PriceKopecks <= PriceTo * 100);
        if (YearFrom is > 1885) query = query.Where(vehicle => vehicle.Year >= YearFrom);
        query = VehicleCatalogQuery.FilterSpecifications(query, Powertrain, Drive, Transmission, DisplacementFrom, DisplacementTo, HorsepowerFrom, HorsepowerTo);
        query = VehicleCatalogQuery.Sort(query, Sort);
        Vehicles = await query.ToListAsync(cancellationToken);
        PrimaryPhotoUrls = Vehicles.ToDictionary(vehicle => vehicle.Id, vehicle =>
            photoStorage.GetGallery(vehicle)[0]);
        TotalCount = Vehicles.Count;
    }
}
