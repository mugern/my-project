namespace Application.Sales;

/// <summary>Состояние попытки оформить продажу.</summary>
public enum PurchaseSaleCompletionStatus
{
    Completed,
    RequestNotFound,
    InvalidState,
    ConcurrencyConflict
}

/// <summary>Итог транзакции оформления продажи.</summary>
public sealed record PurchaseSaleCompletionResult(
    PurchaseSaleCompletionStatus Status,
    int? SaleId = null,
    long? AmountKopecks = null,
    int ClosedRequestCount = 0);

/// <summary>Оформляет продажу по подтверждённой заявке.</summary>
public interface IPurchaseSaleCompletionService
{
    Task<PurchaseSaleCompletionResult> CompleteAsync(int requestId, string managerId, CancellationToken cancellationToken);
}
