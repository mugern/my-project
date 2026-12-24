namespace Domain;

/// <summary>Заявка покупателя на конкретный автомобиль.</summary>
public sealed class PurchaseRequest
{
    private PurchaseRequest()
    {
        this.CustomerName = string.Empty;
        this.CustomerPhone = string.Empty;
    }

    internal PurchaseRequest(Vehicle vehicle, string customerName, string customerPhone, DateTimeOffset createdAtUtc)
        : this(vehicle.Id, customerName, customerPhone, createdAtUtc)
    {
        this.Vehicle = vehicle;
    }

    private PurchaseRequest(int vehicleId, string customerName, string customerPhone, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerPhone);
        this.VehicleId = vehicleId;
        this.CustomerName = customerName.Trim();
        this.CustomerPhone = customerPhone.Trim();
        this.CreatedAtUtc = createdAtUtc.ToUniversalTime();
        this.Status = RequestStatus.New;
    }

    /// <summary>Получает идентификатор заявки.</summary>
    public int Id { get; private set; }

    /// <summary>Получает номер версии для обнаружения конкурентных изменений.</summary>
    public int Version { get; private set; }

    /// <summary>Получает идентификатор автомобиля.</summary>
    public int VehicleId { get; private set; }

    /// <summary>Получает автомобиль, на который подана заявка.</summary>
    public Vehicle Vehicle { get; private set; } = null!;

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

    /// <summary>Подтверждает заявку и фиксирует цену автомобиля.</summary>
    /// <param name="vehicle">Автомобиль, к которому относится заявка.</param>
    /// <exception cref="InvalidOperationException">Автомобиль или состояние заявки не допускают переход.</exception>
    public void Confirm(Vehicle vehicle)
    {
        this.EnsureVehicle(vehicle);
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
    /// <param name="vehicle">Автомобиль, к которому относится заявка.</param>
    /// <exception cref="InvalidOperationException">Автомобиль или состояние заявки не допускают переход.</exception>
    public void Cancel(Vehicle vehicle)
    {
        this.EnsureVehicle(vehicle);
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
    /// <param name="vehicle">Автомобиль, к которому относится заявка.</param>
    /// <exception cref="InvalidOperationException">Автомобиль или состояние заявки не допускают переход.</exception>
    public void CompleteSale(Vehicle vehicle)
    {
        this.EnsureVehicle(vehicle);
        if (this.Status != RequestStatus.Confirmed || vehicle.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Оформить продажу можно только по подтверждённой брони.");
        }

        vehicle.MarkSold();
        this.Status = RequestStatus.Completed;
        this.Version++;
    }

    private void EnsureVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (vehicle.Id != this.VehicleId || (vehicle.Id == 0 && !ReferenceEquals(vehicle, this.Vehicle)))
        {
            throw new InvalidOperationException("Заявка относится к другому автомобилю.");
        }
    }
}
