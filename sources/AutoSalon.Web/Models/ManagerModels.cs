using System.ComponentModel.DataAnnotations;
using Domain;

namespace AutoSalon.Web.Models;

public sealed class ManagerLoginModel
{
    [Required(ErrorMessage = "Введите логин.")]
    [Display(Name = "Логин")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль.")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запомнить меня на этом устройстве")]
    public bool RememberMe { get; set; }
}

public sealed class NewVehicleModel : VehicleEditorInput
{
    [Required, StringLength(17, MinimumLength = 17)]
    [Display(Name = "VIN")]
    public string Vin { get; set; } = string.Empty;

    [Required, StringLength(80)]
    [Display(Name = "Марка")]
    public string Brand { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Модель")]
    public string VehicleModel { get; set; } = string.Empty;

    [Range(1886, 2100)]
    [Display(Name = "Год выпуска")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Range(0, 2_000_000)]
    [Display(Name = "Пробег, км")]
    public int Mileage { get; set; }

    [Range(typeof(decimal), "1", "1000000000")]
    [Display(Name = "Цена, ₽")]
    public decimal PriceRub { get; set; }

    [Display(Name = "Фотографии автомобиля")]
    public List<IFormFile> Photos { get; set; } = [];
}

public sealed class EditVehicleModel : VehicleEditorInput
{
    public IReadOnlyList<string> StoredPhotos { get; set; } = [];
    public int Id { get; set; }
    public string Vin { get; set; } = string.Empty;

    [Required, StringLength(80)]
    [Display(Name = "Марка")]
    public string Brand { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Модель")]
    public string VehicleModel { get; set; } = string.Empty;

    [Range(1886, 2100)]
    [Display(Name = "Год выпуска")]
    public int Year { get; set; }

    [Range(0, 2_000_000)]
    [Display(Name = "Пробег, км")]
    public int Mileage { get; set; }
}

public sealed class ManagerDashboardModel
{
    public IReadOnlyList<Vehicle> Vehicles { get; init; } = [];
    public IReadOnlyList<ManagerRequestRow> Requests { get; init; } = [];
    public IReadOnlyList<ManagerSaleRow> Sales { get; init; } = [];
}

public sealed record ManagerRequestRow(int Id, int VehicleId, string VehicleName, string CustomerName, string CustomerPhone, DateTimeOffset CreatedAtUtc, RequestStatus Status, long? AgreedPriceKopecks);
public sealed record ManagerRequestDetailsModel(ManagerRequestRow Request, Vehicle Vehicle, IReadOnlyList<string> PhotoUrls);
public sealed record ManagerVehicleCardModel(Vehicle Vehicle, IReadOnlyList<string> PhotoUrls);
public sealed record ManagerSaleRow(int Id, string VehicleName, string CustomerName, long AmountKopecks, DateTimeOffset SoldAtUtc);
