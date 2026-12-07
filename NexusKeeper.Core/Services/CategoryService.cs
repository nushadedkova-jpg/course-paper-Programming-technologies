using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;

namespace NexusKeeper.Core.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> GetAllAsync(int userId);
    Task<Dictionary<int, int>> GetUsageAsync(int userId);
    Task<Category> CreateAsync(int userId, string name, TransactionType type);
    Task UpdateAsync(int userId, int categoryId, string name, TransactionType type);
    Task DeleteAsync(int userId, int categoryId);
}

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;

    public CategoryService(ICategoryRepository categories)
    {
        _categories = categories;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(int userId) =>
        await _categories.GetByUserAsync(userId);

    public Task<Dictionary<int, int>> GetUsageAsync(int userId) =>
        _categories.GetUsageCountsAsync(userId);

    public async Task<Category> CreateAsync(int userId, string name, TransactionType type)
    {
        name = ValidateName(name);
        if (await _categories.ExistsAsync(userId, name, type))
            throw new BusinessRuleException("Такая категория уже существует.");

        var category = new Category { UserId = userId, Name = name, Type = type };
        await _categories.AddAsync(category);
        return category;
    }

    public async Task UpdateAsync(int userId, int categoryId, string name, TransactionType type)
    {
        var category = await FindOwnAsync(userId, categoryId);
        name = ValidateName(name);

        if (await _categories.ExistsAsync(userId, name, type, excludeId: categoryId))
            throw new BusinessRuleException("Такая категория уже существует.");

        // Смена типа у категории с операциями изменила бы баланс задним числом
        if (category.Type != type && await _categories.HasTransactionsAsync(categoryId))
            throw new BusinessRuleException("Нельзя менять тип категории, в которой уже есть операции.");

        category.Name = name;
        category.Type = type;
        await _categories.UpdateAsync(category);
    }

    public async Task DeleteAsync(int userId, int categoryId)
    {
        await FindOwnAsync(userId, categoryId);
        if (await _categories.HasTransactionsAsync(categoryId))
            throw new BusinessRuleException("Нельзя удалить категорию, в которой есть операции.");

        await _categories.DeleteAsync(categoryId);
    }

    private async Task<Category> FindOwnAsync(int userId, int categoryId)
    {
        var category = await _categories.GetByIdAsync(categoryId);
        return category is not null && category.UserId == userId
            ? category
            : throw new BusinessRuleException("Категория не найдена.");
    }

    private static string ValidateName(string? name)
    {
        name = (name ?? string.Empty).Trim();
        if (name.Length is < 1 or > 50)
            throw new BusinessRuleException("Название категории — от 1 до 50 символов.");
        return name;
    }
}
