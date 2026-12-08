using System.ComponentModel.DataAnnotations;
using Domain;

namespace AutoSalon.Web.Models;

public sealed class CatalogFilter
{
    public string? Search { get; set; }
    public long? PriceFrom { get; set; }
    public long? PriceTo { get; set; }
    public int? YearFrom { get; set; }
    public string Sort { get; set; } = "newest";
}

public sealed record CatalogPageModel(CatalogFilter Filter, IReadOnlyList<Vehicle> Vehicles, int TotalCount);

public sealed class RequestFormModel
{
    public int VehicleId { get; set; }
    public int RequestId { get; set; }
    public string VehicleName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите имя")]
    [StringLength(160, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 160 символов")]
    [Display(Name = "Ваше имя")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите телефон")]
    [Phone(ErrorMessage = "Проверьте формат телефона")]
    [StringLength(40)]
    [Display(Name = "Телефон")]
    public string CustomerPhone { get; set; } = string.Empty;
}
