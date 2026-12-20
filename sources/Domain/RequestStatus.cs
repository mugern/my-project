namespace Domain;

/// <summary>Состояние обращения покупателя.</summary>
public enum RequestStatus
{
    /// <summary>Состояние заявки не задано.</summary>
    None = 0,

    /// <summary>Заявка ожидает рассмотрения.</summary>
    New = 1,

    /// <summary>Автомобиль забронирован, цена зафиксирована.</summary>
    Confirmed = 2,

    /// <summary>Заявка отменена.</summary>
    Cancelled = 3,

    /// <summary>По заявке оформлена продажа.</summary>
    Completed = 4,
}
