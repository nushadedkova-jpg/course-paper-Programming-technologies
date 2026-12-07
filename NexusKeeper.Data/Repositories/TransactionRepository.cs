using Microsoft.EntityFrameworkCore;
using NexusKeeper.Models;

namespace NexusKeeper.Data.Repositories;

public interface ITransactionRepository : IRepository<Transaction>
{
    /// <summary>Операции пользователя с фильтрами по датам (включительно), категории и типу.</summary>
    Task<List<Transaction>> GetFilteredAsync(int userId, DateTime? from, DateTime? to,
        int? categoryId, TransactionType? type);

    /// <summary>Суммарные доходы и расходы пользователя за всё время.</summary>
    Task<(decimal Income, decimal Expense)> GetTotalsAsync(int userId);
}

public class TransactionRepository : RepositoryBase<Transaction>, ITransactionRepository
{
    public TransactionRepository(AppDbContext context) : base(context) { }

    public override async Task<Transaction?> GetByIdAsync(int id) =>
        await Context.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id);

    // Обновляем только саму операцию, а не весь граф связанных сущностей
    public override async Task UpdateAsync(Transaction entity)
    {
        Context.Entry(entity).State = EntityState.Modified;
        await Context.SaveChangesAsync();
    }

    // Сортировку и поиск по тексту выполняет сервис: SQLite не умеет сортировать decimal
    // и сравнивать кириллицу без учёта регистра на стороне БД.
    public async Task<List<Transaction>> GetFilteredAsync(int userId, DateTime? from, DateTime? to,
        int? categoryId, TransactionType? type)
    {
        var query = Context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Where(t => t.UserId == userId);

        if (from.HasValue)
        {
            var start = from.Value.Date;
            query = query.Where(t => t.Date >= start);
        }

        if (to.HasValue)
        {
            var endExclusive = to.Value.Date.AddDays(1);
            query = query.Where(t => t.Date < endExclusive);
        }

        if (categoryId.HasValue)
            query = query.Where(t => t.CategoryId == categoryId.Value);

        if (type.HasValue)
            query = query.Where(t => t.Category.Type == type.Value);

        return await query.ToListAsync();
    }

    public async Task<(decimal Income, decimal Expense)> GetTotalsAsync(int userId)
    {
        var rows = await Context.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .Select(t => new { t.Amount, t.Category.Type })
            .ToListAsync();

        var income = rows.Where(r => r.Type == TransactionType.Income).Sum(r => r.Amount);
        var expense = rows.Where(r => r.Type == TransactionType.Expense).Sum(r => r.Amount);
        return (income, expense);
    }
}
