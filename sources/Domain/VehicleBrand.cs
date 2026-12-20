namespace Domain;

/// <summary>Название марки автомобиля.</summary>
public sealed record VehicleBrand
{
    /// <summary>Проверяет и нормализует название марки.</summary>
    /// <param name="name">Название длиной до 80 символов.</param>
    /// <exception cref="ArgumentException">Название пусто или превышает допустимую длину.</exception>
    public VehicleBrand(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var normalized = name.Trim();
        if (normalized.Length > 80)
        {
            throw new ArgumentException("Название марки не должно превышать 80 символов.", nameof(name));
        }

        this.Name = normalized;
    }

    /// <summary>Получает нормализованное название.</summary>
    public string Name { get; }
}
