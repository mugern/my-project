namespace Domain;

/// <summary>Название модели автомобиля.</summary>
public sealed record VehicleModel
{
    /// <summary>Проверяет и нормализует название модели.</summary>
    /// <param name="name">Название длиной до 120 символов.</param>
    /// <exception cref="ArgumentException">Название пусто или превышает допустимую длину.</exception>
    public VehicleModel(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var normalized = name.Trim();
        if (normalized.Length > 120)
        {
            throw new ArgumentException("Название модели не должно превышать 120 символов.", nameof(name));
        }

        this.Name = normalized;
    }

    /// <summary>Получает нормализованное название.</summary>
    public string Name { get; }
}
