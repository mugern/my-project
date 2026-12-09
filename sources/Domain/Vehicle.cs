namespace Domain;

/// <summary>Автомобиль, выставленный на продажу.</summary>
public sealed class Vehicle
{
    private Vehicle()
    {
        this.Vin = string.Empty;
        this.Brand = string.Empty;
        this.Model = string.Empty;
    }

    private Vehicle(
        string vin,
        string brand,
        string model,
        int year,
        int mileage,
        long priceKopecks)
    {
        this.Vin = vin;
        this.Brand = brand;
        this.Model = model;
        this.Year = year;
        this.Mileage = mileage;
        this.PriceKopecks = priceKopecks;
        this.Status = VehicleStatus.Available;
    }

    /// <summary>Получает идентификационный номер автомобиля.</summary>
    public int Id { get; private set; }

    /// <summary>Получает номер версии для обнаружения конкурентных изменений.</summary>
    public int Version { get; private set; }

    /// <summary>Получает идентификационный номер автомобиля.</summary>
    public string Vin { get; private set; }

    /// <summary>Получает марку автомобиля.</summary>
    public string Brand { get; private set; }

    /// <summary>Получает модель автомобиля.</summary>
    public string Model { get; private set; }

    /// <summary>Получает год выпуска.</summary>
    public int Year { get; private set; }

    /// <summary>Получает пробег в километрах.</summary>
    public int Mileage { get; private set; }

    /// <summary>Получает цену в копейках.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Получает текущее состояние.</summary>
    public VehicleStatus Status { get; private set; }

    /// <summary>Создаёт доступный автомобиль после проверки полей.</summary>
    public static Vehicle Create(
        string vin,
        string brand,
        string model,
        int year,
        int mileage,
        long priceKopecks,
        int currentYear)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vin);
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        var normalizedVin = vin.Trim().ToUpperInvariant();
        if (normalizedVin.Length != 17 ||
            normalizedVin.Any(character =>
                !((character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9')) ||
                character is 'I' or 'O' or 'Q'))
        {
            throw new ArgumentException("VIN должен содержать 17 допустимых латинских символов.", nameof(vin));
        }

        if (year < 1886 || year > currentYear + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(year));
        }

        if (mileage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mileage));
        }

        if (priceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks));
        }

        return new Vehicle(normalizedVin, brand.Trim(), model.Trim(), year, mileage, priceKopecks);
    }

    /// <summary>Меняет цену, если автомобиль ещё доступен.</summary>
    public void ChangePrice(long priceKopecks)
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Цену можно менять только у автомобиля в наличии.");
        }

        if (priceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks));
        }

        this.PriceKopecks = priceKopecks;
    }

    /// <summary>Изменяет описание автомобиля, пока он не продан.</summary>
    public void ChangeDetails(string brand, string model, int year, int mileage, int currentYear)
    {
        if (this.Status == VehicleStatus.Sold)
        {
            throw new InvalidOperationException("Нельзя редактировать проданный автомобиль.");
        }

        var validated = Create(this.Vin, brand, model, year, mileage, this.PriceKopecks, currentYear);
        this.Brand = validated.Brand;
        this.Model = validated.Model;
        this.Year = validated.Year;
        this.Mileage = validated.Mileage;
    }

    /// <summary>Резервирует доступный автомобиль.</summary>
    public void Reserve()
    {
        if (this.Status != VehicleStatus.Available)
        {
            throw new InvalidOperationException("Резервировать можно только доступный автомобиль.");
        }

        this.Status = VehicleStatus.Reserved;
        this.Version++;
    }

    /// <summary>Возвращает зарезервированный автомобиль в каталог.</summary>
    public void ReleaseReservation()
    {
        if (this.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Освободить можно только зарезервированный автомобиль.");
        }

        this.Status = VehicleStatus.Available;
        this.Version++;
    }

    /// <summary>Помечает зарезервированный автомобиль проданным.</summary>
    public void MarkSold()
    {
        if (this.Status != VehicleStatus.Reserved)
        {
            throw new InvalidOperationException("Продать можно только зарезервированный автомобиль.");
        }

        this.Status = VehicleStatus.Sold;
        this.Version++;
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
