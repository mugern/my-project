namespace Domain;

/// <summary>Автомобиль, выставленный на продажу.</summary>
public sealed class Vehicle
{
    private readonly List<PurchaseRequest> purchaseRequests = [];

    // EF Core заполняет свойства при загрузке автомобиля из базы.
    private Vehicle()
    {
    }

    /// <summary>Добавляет автомобиль в каталог со статусом «В наличии».</summary>
    /// <param name="vin">VIN из 17 латинских букв и цифр без I, O и Q.</param>
    /// <param name="brand">Марка автомобиля.</param>
    /// <param name="model">Модель автомобиля.</param>
    /// <param name="year">Год выпуска от 1886 до следующего календарного года включительно.</param>
    /// <param name="mileage">Неотрицательный пробег в километрах.</param>
    /// <param name="priceKopecks">Положительная цена в копейках.</param>
    /// <param name="currentYear">Текущий календарный год для проверки года выпуска.</param>
    /// <exception cref="ArgumentException">Неверный VIN, пустая марка или модель.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Числовой параметр вне допустимых границ.</exception>
    public Vehicle(
        string vin,
        string brand,
        string model,
        int year,
        int mileage,
        long priceKopecks,
        int currentYear)
    {
        this.Vin = vin;
        this.PriceKopecks = priceKopecks;
        this.Status = VehicleStatus.Available;
        this.ChangeDetails(brand, model, year, mileage, currentYear);
    }

    /// <summary>Добавляет автомобиль с указанными техническими характеристиками.</summary>
    public Vehicle(string vin, string brand, string model, int year, int mileage, long priceKopecks,
        int currentYear, VehicleSpecifications specifications)
        : this(vin, brand, model, year, mileage, priceKopecks, currentYear)
    {
        this.ChangeSpecifications(specifications);
    }

    /// <summary>Получает ключ автомобиля в каталоге.</summary>
    public int Id { get; private set; }

    /// <summary>Получает номер версии для обнаружения конкурентных изменений.</summary>
    public int Version { get; private set; }

    /// <summary>Получает заявки покупателей на этот автомобиль.</summary>
    public IReadOnlyCollection<PurchaseRequest> PurchaseRequests => this.purchaseRequests.AsReadOnly();

    /// <summary>Получает VIN в верхнем регистре без пробелов по краям.</summary>
    public string Vin
    {
        get;
        private init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, "vin");
            var vin = value.Trim().ToUpperInvariant();
            if (vin.Length != 17 || vin.Any(c => !char.IsAsciiLetterOrDigit(c) || c is 'I' or 'O' or 'Q'))
            {
                throw new ArgumentException("VIN должен содержать 17 латинских букв или цифр без I, O и Q.", nameof(vin));
            }

            field = vin;
        }
    } = null!;

    /// <summary>Получает марку автомобиля.</summary>
    public string Brand { get; private set; } = null!;

    /// <summary>Получает модель автомобиля.</summary>
    public string Model { get; private set; } = null!;

    /// <summary>Получает описание конкретного автомобиля.</summary>
    public string? Description { get; private set; }

    /// <summary>Обновляет необязательное описание автомобиля.</summary>
    public void ChangeDescription(string? description)
    {
        if (this.Status is not (VehicleStatus.Available or VehicleStatus.Reserved))
            throw new InvalidOperationException("Редактировать можно только доступный или забронированный автомобиль.");
        var value = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (value?.Length > 2000) throw new ArgumentException("Описание не должно превышать 2000 символов.", nameof(description));
        this.Description = value;
        this.Version++;
    }

    /// <summary>Получает год выпуска.</summary>
    public int Year { get; private set; }

    /// <summary>Получает пробег в километрах.</summary>
    public int Mileage { get; private set; }

    /// <summary>Получает тип силовой установки.</summary>
    public PowertrainType Powertrain { get; private set; }

    /// <summary>Получает тип привода.</summary>
    public DrivetrainType Drive { get; private set; }

    /// <summary>Получает тип коробки передач.</summary>
    public TransmissionType Transmission { get; private set; }

    /// <summary>Получает рабочий объём ДВС в см³, если он указан.</summary>
    public int? EngineDisplacementCc { get; private set; }

    /// <summary>Получает мощность силовой установки в лошадиных силах, если она указана.</summary>
    public int? Horsepower { get; private set; }

    /// <summary>Обновляет технические характеристики автомобиля.</summary>
    public void ChangeSpecifications(VehicleSpecifications specifications)
    {
        ArgumentNullException.ThrowIfNull(specifications);
        if (this.Status is not (VehicleStatus.Available or VehicleStatus.Reserved))
            throw new InvalidOperationException("Редактировать можно только доступный или забронированный автомобиль.");

        this.Powertrain = specifications.Powertrain;
        this.Drive = specifications.Drive;
        this.Transmission = specifications.Transmission;
        this.EngineDisplacementCc = specifications.EngineDisplacementCc;
        this.Horsepower = specifications.Horsepower;
        this.Version++;
    }

    /// <summary>Получает цену в копейках.</summary>
    public long PriceKopecks
    {
        get;
        private set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value, "priceKopecks");
            field = value;
        }
    }

    /// <summary>Получает текущее состояние автомобиля.</summary>
    public VehicleStatus Status { get; private set; }

    /// <summary>Обновляет цену автомобиля.</summary>
    /// <param name="priceKopecks">Новая цена в копейках.</param>
    /// <exception cref="ArgumentOutOfRangeException">Цена не положительна.</exception>
    /// <exception cref="InvalidOperationException">Статус автомобиля запрещает изменение цены.</exception>
    public void ChangePrice(long priceKopecks)
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Цену можно менять только у автомобиля в наличии.");
        }

        this.PriceKopecks = priceKopecks;
        this.Version++;
    }

    /// <summary>Обновляет характеристики автомобиля после проверки всех полей.</summary>
    /// <param name="brand">Марка автомобиля.</param>
    /// <param name="model">Модель автомобиля.</param>
    /// <param name="year">Год выпуска.</param>
    /// <param name="mileage">Пробег в километрах.</param>
    /// <param name="currentYear">Текущий календарный год.</param>
    /// <exception cref="InvalidOperationException">Автомобиль недоступен для редактирования.</exception>
    /// <exception cref="ArgumentException">Марка или модель не заполнена.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Год выпуска или пробег вне допустимых границ.</exception>
    public void ChangeDetails(string brand, string model, int year, int mileage, int currentYear)
    {
        if (this.Status is not (VehicleStatus.Available or VehicleStatus.Reserved))
        {
            throw new InvalidOperationException("Редактировать можно только доступный или забронированный автомобиль.");
        }

        var validatedBrand = new VehicleBrand(brand);
        var validatedModel = new VehicleModel(model);
        if (year < 1886 || year > currentYear + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(year));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(mileage);
        this.Brand = validatedBrand.Name;
        this.Model = validatedModel.Name;
        this.Year = year;
        this.Mileage = mileage;
        this.Version++;
    }

    /// <summary>Резервирует доступный автомобиль.</summary>
    /// <exception cref="InvalidOperationException">Автомобиль недоступен для бронирования.</exception>
    internal void Reserve()
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Резервировать можно только доступный автомобиль.");
        }

        this.Status = VehicleStatus.Reserved;
        this.Version++;
    }

    /// <summary>Возвращает зарезервированный автомобиль в каталог.</summary>
    /// <exception cref="InvalidOperationException">У автомобиля нет брони.</exception>
    internal void ReleaseReservation()
    {
        if (this.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Освободить можно только зарезервированный автомобиль.");
        }

        this.Status = VehicleStatus.Available;
        this.Version++;
    }

    /// <summary>Помечает зарезервированный автомобиль проданным.</summary>
    /// <exception cref="InvalidOperationException">Автомобиль не забронирован.</exception>
    internal void MarkSold()
    {
        if (this.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Продать можно только зарезервированный автомобиль.");
        }

        this.Status = VehicleStatus.Sold;
        this.Version++;
        foreach (var request in this.purchaseRequests.Where(request => request.Status == RequestStatus.New))
        {
            request.Cancel(this);
        }
    }

    /// <summary>Регистрирует новую заявку на доступный автомобиль.</summary>
    /// <param name="customerName">Имя покупателя.</param>
    /// <param name="customerPhone">Контактный телефон.</param>
    /// <param name="createdAtUtc">Время подачи заявки.</param>
    /// <returns>Заявка, связанная с этим автомобилем.</returns>
    /// <exception cref="ArgumentException">Имя или телефон не заполнены.</exception>
    /// <exception cref="InvalidOperationException">Автомобиль недоступен.</exception>
    public PurchaseRequest RegisterPurchaseRequest(string customerName, string customerPhone, DateTimeOffset createdAtUtc)
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Обращение можно подать только на доступный автомобиль.");
        }

        var request = new PurchaseRequest(this, customerName, customerPhone, createdAtUtc);
        this.purchaseRequests.Add(request);
        this.Version++;
        return request;
    }

    /// <summary>Регистрирует обращение и обнаруживает параллельное резервирование автомобиля.</summary>
    public void RegisterPurchaseRequest()
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Обращение можно подать только на доступный автомобиль.");
        }

        this.Version++;
    }
}
