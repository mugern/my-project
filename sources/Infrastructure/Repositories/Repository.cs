using Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>Общие операции EF Core. Изменения сохраняются через единицу работы.</summary>
public class Repository<TEntity>(AutoSalonDbContext context) : IRepository<TEntity> where TEntity : class
{
    protected AutoSalonDbContext Context { get; } = context;
    protected DbSet<TEntity> Entities => this.Context.Set<TEntity>();

    public async Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await this.Entities.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken) =>
        await this.Entities.ToListAsync(cancellationToken);

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken) =>
        await this.Entities.AddAsync(entity, cancellationToken);

    public void Update(TEntity entity) => this.Entities.Update(entity);

    public void Remove(TEntity entity) => this.Entities.Remove(entity);
}

/// <summary>Сохраняет изменения в общем контексте и переводит ошибки EF в ошибки приложения.</summary>
public sealed class UnitOfWork(AutoSalonDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new PersistenceConflictException("Данные были изменены другим пользователем.", exception);
        }
        catch (DbUpdateException exception)
        {
            throw new PersistenceException("Не удалось сохранить данные.", exception);
        }
    }
}
