using System.ComponentModel.DataAnnotations;

namespace AutoSalon.Web.Models;

/// <summary>Контактные данные для обращения по автомобилю.</summary>
public sealed class PurchaseRequestInput
{
    [Required, StringLength(160, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, Phone, StringLength(40)]
    public string CustomerPhone { get; set; } = string.Empty;
}

/// <summary>Подтверждение регистрации обращения.</summary>
public sealed record PurchaseRequestCreatedResponse(int RequestId);

/// <summary>Публичные данные страницы подтверждения обращения.</summary>
public sealed record RequestConfirmationModel(int RequestId, string VehicleName);
