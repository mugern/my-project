using System.ComponentModel.DataAnnotations;

namespace AutoSalon.Web.Models;

/// <summary>Контактные данные для обращения по автомобилю.</summary>
public sealed class PurchaseRequestInput
{
    [Required(ErrorMessage = "Укажите имя"), StringLength(160, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 160 символов"), PersonName]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите телефон"), RussianPhone]
    public string CustomerPhone { get; set; } = string.Empty;
}

/// <summary>Подтверждение регистрации обращения.</summary>
public sealed record PurchaseRequestCreatedResponse(int RequestId);

/// <summary>Публичные данные страницы подтверждения обращения.</summary>
public sealed record RequestConfirmationModel(int RequestId, string VehicleName);
