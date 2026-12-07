using Microsoft.EntityFrameworkCore;
using NexusKeeper.Models;

namespace NexusKeeper.Data.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<List<Category>> GetByUserAsync(int userId);
    Task<bool> ExistsAsync(int userId, string name, TransactionType type, int? excludeId = null);
    Task<bool> HasTransactionsAsync(int categoryId);
    /// <summary>Сколько операций в каждой категории пользователя (CategoryId → количество).</summary>
    Task<Dictionary<int, int>> GetUsageCountsAsync(int userId);
    Task AddRangeAsync(IEnumerable<Category> categories);
}

public class CategoryRepository : RepositoryBase<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext context) : base(context) { }

    public async Task<List<Category>> GetByUserAsync(int userId) =>
        await Context.Categories
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int userId, string name, TransactionType type, int? excludeId = null) =>
        await Context.Categories.AnyAsync(c =>
            c.UserId == userId &&
            c.Name == name &&
            c.Type == type &&
            (excludeId == null || c.Id != excludeId));

    public async Task<bool> HasTransactionsAsync(int categoryId) =>
        await Context.Transactions.AnyAsync(t => t.CategoryId == categoryId);

    public async Task<Dictionary<int, int>> GetUsageCountsAsync(int userId) =>
        await Context.Transactions
            .Where(t => t.UserId == userId)
            .GroupBy(t => t.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

    public async Task AddRangeAsync(IEnumerable<Category> categories)
    {
        await Context.Categories.AddRangeAsync(categories);
        await Context.SaveChangesAsync();
    }
}
