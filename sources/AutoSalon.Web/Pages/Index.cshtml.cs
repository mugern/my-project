using AutoSalon.Web.Models;
using Application.Catalog;
using Application.Persistence;
using Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AutoSalon.Web.Services;

namespace AutoSalon.Web.Pages;

public sealed class IndexModel(IVehicleRepository vehicles, VehiclePhotoStorage photoStorage, ReviewDevice reviewDevice, ReviewReader reviews) : PageModel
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
    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || PriceFrom.HasValue || PriceTo.HasValue || HasExtraFilters || Sort != "newest";
    public bool HasExtraFilters => YearFrom.HasValue ||
        Powertrain.HasValue || Drive.HasValue || Transmission.HasValue || DisplacementFrom.HasValue || DisplacementTo.HasValue ||
        HorsepowerFrom.HasValue || HorsepowerTo.HasValue;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var deviceHash = reviewDevice.GetOrCreate(this.HttpContext);
        _ = int.TryParse(this.Request.Query["reviewPage"], out var reviewPage);
        this.Reviews = await reviews.ReadAsync(deviceHash, Math.Max(1, reviewPage), cancellationToken);
        Sort ??= "newest";
        var filter = new VehicleCatalogFilter(Search: Search, PriceFrom: PriceFrom, PriceTo: PriceTo, YearFrom: YearFrom,
            Powertrain: Powertrain, Drive: Drive, Transmission: Transmission, DisplacementFrom: DisplacementFrom,
            DisplacementTo: DisplacementTo, HorsepowerFrom: HorsepowerFrom, HorsepowerTo: HorsepowerTo, Sort: Sort);
        if (!ModelState.IsValid || !VehicleCatalogRules.IsValid(filter))
        {
            TempData["Notice"] = "Проверьте диапазон цен, год выпуска и технические характеристики.";
            return;
        }
        Vehicles = await vehicles.SearchAsync(filter, cancellationToken);
        PrimaryPhotoUrls = Vehicles.ToDictionary(vehicle => vehicle.Id, vehicle =>
            photoStorage.GetGallery(vehicle)[0]);
        TotalCount = Vehicles.Count;
    }
}
