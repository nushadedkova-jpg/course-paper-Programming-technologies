using NexusKeeper.Models;

namespace NexusKeeper.Core.Services;

/// <summary>Набор категорий, который создаётся каждому новому пользователю.</summary>
public static class DefaultCategories
{
    public static List<Category> For(int userId) => new()
    {
        new() { UserId = userId, Name = "Зарплата", Type = TransactionType.Income },
        new() { UserId = userId, Name = "Подработка", Type = TransactionType.Income },
        new() { UserId = userId, Name = "Подарки", Type = TransactionType.Income },
        new() { UserId = userId, Name = "Продукты", Type = TransactionType.Expense },
        new() { UserId = userId, Name = "Транспорт", Type = TransactionType.Expense },
        new() { UserId = userId, Name = "Жильё", Type = TransactionType.Expense },
        new() { UserId = userId, Name = "Развлечения", Type = TransactionType.Expense },
        new() { UserId = userId, Name = "Здоровье", Type = TransactionType.Expense }
    };
}
