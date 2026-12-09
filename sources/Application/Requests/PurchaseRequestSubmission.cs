namespace Application.Requests;

/// <summary>Результат попытки подать обращение покупателя.</summary>
public enum PurchaseRequestSubmissionStatus
{
    Created,
    VehicleNotFound,
    VehicleUnavailable,
    ConcurrencyConflict
}

/// <summary>Результат регистрации обращения.</summary>
public sealed record PurchaseRequestSubmissionResult(PurchaseRequestSubmissionStatus Status, int? RequestId = null);

/// <summary>Регистрирует обращение на доступный автомобиль.</summary>
public interface IPurchaseRequestSubmissionService
{
    Task<PurchaseRequestSubmissionResult> SubmitAsync(
        int vehicleId,
        string customerName,
        string customerPhone,
        CancellationToken cancellationToken);
}
