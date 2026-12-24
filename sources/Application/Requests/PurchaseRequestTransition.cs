using Domain;

namespace Application.Requests;

/// <summary>Результат изменения состояния заявки.</summary>
public sealed record PurchaseRequestTransitionResult(bool Found, bool Succeeded, RequestStatus Status = RequestStatus.None,
    VehicleStatus VehicleStatus = VehicleStatus.None, long? AgreedPriceKopecks = null);

/// <summary>Подтверждает или отменяет бронь в одной транзакции.</summary>
public interface IPurchaseRequestTransitionService
{
    Task<PurchaseRequestTransitionResult> ConfirmAsync(int id, CancellationToken cancellationToken);
    Task<PurchaseRequestTransitionResult> CancelAsync(int id, CancellationToken cancellationToken);
}
