using Microsoft.EntityFrameworkCore;
using NexusKeeper.Data;
using NexusKeeper.Models;

namespace NexusKeeper.Tests;

internal static class TestData
{
    // Каждый тест получает свежую базу в памяти с уникальным именем
    public static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    public static User User(int id, string email = "user@test.com") =>
        new() { Id = id, FullName = $"User {id}", Email = email, PasswordHash = "hash" };

    public static Category Category(int id, int userId, string name, TransactionType type) =>
        new() { Id = id, UserId = userId, Name = name, Type = type };

    public static Transaction Transaction(int userId, int categoryId, decimal amount, DateTime date, string description = "test") =>
        new() { UserId = userId, CategoryId = categoryId, Amount = amount, Date = date, Description = description };
}
