using Microsoft.EntityFrameworkCore;

namespace NexusKeeper.Data.Repositories;

/// <summary>Общая реализация CRUD, чтобы не дублировать код в каждом репозитории.</summary>
public abstract class RepositoryBase<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Context;

    protected RepositoryBase(AppDbContext context)
    {
        Context = context;
    }

    public virtual async Task<T?> GetByIdAsync(int id) =>
        await Context.Set<T>().FindAsync(id);

    public virtual async Task<IEnumerable<T>> GetAllAsync() =>
        await Context.Set<T>().AsNoTracking().ToListAsync();

    public virtual async Task AddAsync(T entity)
    {
        await Context.Set<T>().AddAsync(entity);
        await Context.SaveChangesAsync();
    }

    public virtual async Task UpdateAsync(T entity)
    {
        Context.Set<T>().Update(entity);
        await Context.SaveChangesAsync();
    }

    public virtual async Task DeleteAsync(int id)
    {
        var entity = await GetByIdAsync(id);
        if (entity is not null)
        {
            Context.Set<T>().Remove(entity);
            await Context.SaveChangesAsync();
        }
    }
}
