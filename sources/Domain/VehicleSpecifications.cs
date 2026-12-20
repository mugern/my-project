namespace Domain;

/// <summary>Тип силовой установки автомобиля.</summary>
public enum PowertrainType
{
    /// <summary>Данные ещё не указаны.</summary>
    None = 0,
    /// <summary>Бензиновый двигатель.</summary>
    Petrol = 1,
    /// <summary>Дизельный двигатель.</summary>
    Diesel = 2,
    /// <summary>Гибридная силовая установка.</summary>
    Hybrid = 3,
    /// <summary>Подключаемый гибрид.</summary>
    PlugInHybrid = 4,
    /// <summary>Электрическая силовая установка.</summary>
    Electric = 5,
    /// <summary>Газовый двигатель.</summary>
    Gas = 6,
    /// <summary>Водородная силовая установка.</summary>
    Hydrogen = 7,
    /// <summary>Другой тип силовой установки.</summary>
    Other = 8,
}

/// <summary>Ведущие колёса автомобиля.</summary>
public enum DrivetrainType
{
    /// <summary>Данные ещё не указаны.</summary>
    None = 0,
    /// <summary>Передний привод.</summary>
    Front = 1,
    /// <summary>Задний привод.</summary>
    Rear = 2,
    /// <summary>Полный привод.</summary>
    AllWheel = 3,
    /// <summary>Другой тип привода.</summary>
    Other = 4,
}

/// <summary>Тип коробки передач.</summary>
public enum TransmissionType
{
    /// <summary>Данные ещё не указаны.</summary>
    None = 0,
    /// <summary>Автоматическая коробка.</summary>
    Automatic = 1,
    /// <summary>Механическая коробка.</summary>
    Manual = 2,
    /// <summary>Роботизированная коробка.</summary>
    Robot = 3,
    /// <summary>Вариатор.</summary>
    Variator = 4,
    /// <summary>Одноступенчатый редуктор.</summary>
    SingleSpeed = 5,
    /// <summary>Другая коробка передач.</summary>
    Other = 6,
}

/// <summary>Проверенные технические характеристики автомобиля.</summary>
public sealed class VehicleSpecifications
{
    /// <summary>Максимальная допустимая мощность в лошадиных силах.</summary>
    public const int MaximumHorsepower = 10000;

    /// <summary>Проверяет типы, объём двигателя и мощность силовой установки.</summary>
    public VehicleSpecifications(PowertrainType powertrain, DrivetrainType drive, TransmissionType transmission,
        int? engineDisplacementCc, int? horsepower = null)
    {
        if (!Enum.IsDefined(powertrain) || powertrain == PowertrainType.None)
            throw new ArgumentOutOfRangeException(nameof(powertrain));
        if (!Enum.IsDefined(drive) || drive == DrivetrainType.None)
            throw new ArgumentOutOfRangeException(nameof(drive));
        if (!Enum.IsDefined(transmission) || transmission == TransmissionType.None)
            throw new ArgumentOutOfRangeException(nameof(transmission));
        if (engineDisplacementCc is < 50 or > 30000)
            throw new ArgumentOutOfRangeException(nameof(engineDisplacementCc));
        if (powertrain is PowertrainType.Petrol or PowertrainType.Diesel or PowertrainType.Gas or PowertrainType.Hybrid or PowertrainType.PlugInHybrid
            && engineDisplacementCc is null)
            throw new ArgumentException("Укажите рабочий объём двигателя.", nameof(engineDisplacementCc));
        if (powertrain is PowertrainType.Electric or PowertrainType.Hydrogen && engineDisplacementCc is not null)
            throw new ArgumentException("Для этой силовой установки объём ДВС не указывается.", nameof(engineDisplacementCc));
        if (horsepower is < 1 or > MaximumHorsepower)
            throw new ArgumentOutOfRangeException(nameof(horsepower));

        this.Powertrain = powertrain;
        this.Drive = drive;
        this.Transmission = transmission;
        this.EngineDisplacementCc = engineDisplacementCc;
        this.Horsepower = horsepower;
    }

    /// <summary>Тип силовой установки.</summary>
    public PowertrainType Powertrain { get; }
    /// <summary>Тип привода.</summary>
    public DrivetrainType Drive { get; }
    /// <summary>Тип коробки передач.</summary>
    public TransmissionType Transmission { get; }
    /// <summary>Рабочий объём ДВС в см³, если применимо.</summary>
    public int? EngineDisplacementCc { get; }
    /// <summary>Мощность силовой установки в метрических лошадиных силах, если указана.</summary>
    public int? Horsepower { get; }
}
