namespace Domain;

/// <summary>Состояние автомобиля в каталоге автосалона.</summary>
public enum VehicleStatus
{
    /// <summary>Состояние автомобиля не задано.</summary>
    None = 0,

    /// <summary>Автомобиль доступен для бронирования.</summary>
    Available = 1,

    /// <summary>Автомобиль забронирован по подтверждённой заявке.</summary>
    Reserved = 2,

    /// <summary>Продажа автомобиля завершена.</summary>
    Sold = 3,
}
