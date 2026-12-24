namespace Application.Persistence;

/// <summary>Хранение сущностей с целочисленным идентификатором.</summary>
public interface IRepository<TEntity> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken);
    Task AddAsync(TEntity entity, CancellationToken cancellationToken);
    void Update(TEntity entity);
    void Remove(TEntity entity);
}

/// <summary>Сохраняет изменения всех репозиториев в одном контексте.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Ошибка сохранения данных.</summary>
public class PersistenceException(string message, Exception innerException) : Exception(message, innerException);

/// <summary>Данные изменились или нарушено ограничение хранилища.</summary>
public sealed class PersistenceConflictException(string message, Exception innerException)
    : PersistenceException(message, innerException);
