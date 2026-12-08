namespace Domain;

/// <summary>Заявка покупателя на конкретный автомобиль.</summary>
public sealed class PurchaseRequest
{
    private PurchaseRequest()
    {
        this.CustomerName = string.Empty;
        this.CustomerPhone = string.Empty;
    }

    private PurchaseRequest(int vehicleId, string customerName, string customerPhone, DateTimeOffset createdAtUtc)
    {
        this.VehicleId = vehicleId;
        this.CustomerName = customerName;
        this.CustomerPhone = customerPhone;
        this.CreatedAtUtc = createdAtUtc;
        this.Status = RequestStatus.New;
    }

    /// <summary>Получает идентификатор автомобиля.</summary>
    public int Id { get; private set; }

    /// <summary>Получает номер версии для обнаружения конкурентных изменений.</summary>
    public int Version { get; private set; }

    /// <summary>Получает идентификатор автомобиля.</summary>
    public int VehicleId { get; private set; }

    /// <summary>Получает имя покупателя.</summary>
    public string CustomerName { get; private set; }

    /// <summary>Получает телефон покупателя.</summary>
    public string CustomerPhone { get; private set; }

    /// <summary>Получает время создания заявки в UTC.</summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>Получает текущий статус заявки.</summary>
    public RequestStatus Status { get; private set; }

    /// <summary>Получает цену, зафиксированную при бронировании.</summary>
    public long? AgreedPriceKopecks { get; private set; }

    /// <summary>Создаёт новое обращение покупателя.</summary>
    public static PurchaseRequest Create(
        int vehicleId,
        string customerName,
        string customerPhone,
        DateTimeOffset createdAtUtc)
    {
        if (vehicleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerPhone);

        return new PurchaseRequest(
            vehicleId,
            customerName.Trim(),
            customerPhone.Trim(),
            createdAtUtc.ToUniversalTime());
    }

    /// <summary>Подтверждает заявку и фиксирует цену автомобиля.</summary>
    public void Confirm(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (this.Status != RequestStatus.New || vehicle.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Подтвердить можно новую заявку на доступный автомобиль.");
        }

        vehicle.Reserve();
        this.AgreedPriceKopecks = vehicle.PriceKopecks;
        this.Status = RequestStatus.Confirmed;
        this.Version++;
    }

    /// <summary>Отменяет новую заявку или подтверждённую бронь.</summary>
    public void Cancel(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (this.Status is not (RequestStatus.New or RequestStatus.Confirmed))
        {
            throw new InvalidOperationException("Отменить можно только новую заявку или бронь.");
        }

        if (this.Status == RequestStatus.Confirmed)
        {
            vehicle.ReleaseReservation();
        }

        this.Status = RequestStatus.Cancelled;
        this.Version++;
    }

    /// <summary>Завершает подтверждённую заявку продажей.</summary>
    public void CompleteSale(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (this.Status != RequestStatus.Confirmed || vehicle.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Оформить продажу можно только по подтверждённой брони.");
        }

        vehicle.MarkSold();
        this.Status = RequestStatus.Completed;
        this.Version++;
    }
}
