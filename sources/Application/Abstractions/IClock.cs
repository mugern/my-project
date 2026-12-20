namespace Application.Abstractions;

/// <summary>Предоставляет воспроизводимое время операциям приложения.</summary>
public interface IClock
{
    /// <summary>Получает текущий момент времени в UTC.</summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>Получает текущий год UTC для проверки года выпуска.</summary>
    int CurrentYear { get; }
}
