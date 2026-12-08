namespace Domain;

/// <summary>Завершённая продажа автомобиля.</summary>
public sealed class Sale
{
    private Sale()
    {
        this.ManagerId = string.Empty;
    }

    private Sale(int vehicleId, int purchaseRequestId, long amountKopecks, DateTimeOffset soldAtUtc, string managerId)
        : this()
    {
        this.VehicleId = vehicleId;
        this.PurchaseRequestId = purchaseRequestId;
        this.AmountKopecks = amountKopecks;
        this.SoldAtUtc = soldAtUtc.ToUniversalTime();
        this.ManagerId = managerId;
    }

    /// <summary>Получает идентификатор продажи.</summary>
    public int Id { get; private set; }

    /// <summary>Получает идентификатор автомобиля.</summary>
    public int VehicleId { get; private set; }

    /// <summary>Получает идентификатор завершённой заявки.</summary>
    public int PurchaseRequestId { get; private set; }

    /// <summary>Получает сумму продажи в копейках.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Получает время продажи в UTC.</summary>
    public DateTimeOffset SoldAtUtc { get; private set; }

    /// <summary>Получает идентификатор менеджера, оформившего продажу.</summary>
    public string ManagerId { get; private set; }

    /// <summary>Создаёт запись продажи по подтверждённой заявке.</summary>
    public static Sale Create(
        int vehicleId,
        PurchaseRequest request,
        DateTimeOffset soldAtUtc,
        string managerId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(managerId);
        if (vehicleId <= 0 || request.VehicleId != vehicleId)
        {
            throw new ArgumentException("Продажа и заявка должны относиться к одному автомобилю.", nameof(vehicleId));
        }

        if (request.Status != RequestStatus.Completed || request.AgreedPriceKopecks is not > 0)
        {
            throw new InvalidOperationException("Продать можно только завершённую подтверждённую заявку.");
        }

        return new Sale(vehicleId, request.Id, request.AgreedPriceKopecks.Value, soldAtUtc, managerId.Trim());
    }
}
