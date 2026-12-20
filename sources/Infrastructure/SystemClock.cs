using Application.Abstractions;

namespace Infrastructure;

/// <summary>Реализация времени приложения на основе системного поставщика времени.</summary>
public sealed class SystemClock(TimeProvider timeProvider) : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();

    /// <inheritdoc />
    public int CurrentYear => timeProvider.GetUtcNow().UtcDateTime.Year;
}
