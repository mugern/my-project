namespace Domain;

/// <summary>Заявка покупателя на конкретный автомобиль.</summary>
public sealed class PurchaseRequest
{
    internal PurchaseRequest(Vehicle vehicle, string customerName, string customerPhone, DateTimeOffset createdAtUtc)
    {
        this.Vehicle = vehicle;
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerPhone);
        this.CustomerName = customerName.Trim();
        this.CustomerPhone = customerPhone.Trim();
        this.CreatedAtUtc = createdAtUtc.ToUniversalTime();
        this.Status = RequestStatus.New;
    }

    /// <summary>Получает идентификатор автомобиля.</summary>
    public int VehicleId => this.Vehicle.Id;

    /// <summary>Получает автомобиль, на который подана заявка.</summary>
    public Vehicle Vehicle { get; }

    /// <summary>Получает имя покупателя.</summary>
    public string CustomerName { get; }

    /// <summary>Получает телефон покупателя.</summary>
    public string CustomerPhone { get; }

    /// <summary>Получает время создания заявки в UTC.</summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Получает текущий статус заявки.</summary>
    public RequestStatus Status { get; private set; }

    /// <summary>Получает цену, зафиксированную при бронировании.</summary>
    public long? AgreedPriceKopecks { get; private set; }

    /// <summary>Подтверждает заявку и фиксирует цену автомобиля.</summary>
    public void Confirm()
    {
        if (this.Status != RequestStatus.New || this.Vehicle.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Подтвердить можно новую заявку на доступный автомобиль.");
        }

        this.Vehicle.Reserve();
        this.AgreedPriceKopecks = this.Vehicle.PriceKopecks;
        this.Status = RequestStatus.Confirmed;
    }

    /// <summary>Отменяет новую заявку или подтверждённую бронь.</summary>
    public void Cancel()
    {
        if (this.Status is not (RequestStatus.New or RequestStatus.Confirmed))
        {
            throw new InvalidOperationException("Отменить можно только новую заявку или бронь.");
        }

        if (this.Status == RequestStatus.Confirmed)
        {
            this.Vehicle.ReleaseReservation();
        }

        this.Status = RequestStatus.Cancelled;
    }

    /// <summary>Завершает подтверждённую заявку продажей.</summary>
    public void CompleteSale()
    {
        if (this.Status != RequestStatus.Confirmed || this.Vehicle.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Оформить продажу можно только по подтверждённой брони.");
        }

        this.Vehicle.MarkSold();
        this.Status = RequestStatus.Completed;
    }
}
