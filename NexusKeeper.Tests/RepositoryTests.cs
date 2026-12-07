using NexusKeeper.Data;
using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;
using Xunit;

namespace NexusKeeper.Tests;

public class TransactionRepositoryTests
{
    private static async Task<(AppDbContext Context, TransactionRepository Repo)> CreateAsync()
    {
        var context = TestData.CreateContext();
        context.Users.AddRange(TestData.User(1), TestData.User(2, "other@test.com"));
        context.Categories.AddRange(
            TestData.Category(1, 1, "Зарплата", TransactionType.Income),
            TestData.Category(2, 1, "Продукты", TransactionType.Expense),
            TestData.Category(3, 1, "Транспорт", TransactionType.Expense),
            TestData.Category(4, 2, "Чужая", TransactionType.Expense));
        await context.SaveChangesAsync();
        return (context, new TransactionRepository(context));
    }

    [Fact]
    public async Task GetFilteredAsync_ShouldFilterByCategory()
    {
        var (context, repo) = await CreateAsync();
        await using var _ = context;
        context.Transactions.AddRange(
            TestData.Transaction(1, 2, 100, new DateTime(2026, 3, 1)),
            TestData.Transaction(1, 2, 200, new DateTime(2026, 3, 2)),
            TestData.Transaction(1, 3, 300, new DateTime(2026, 3, 3)));
        await context.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(1, null, null, categoryId: 2, type: null);

        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Equal(2, t.CategoryId));
    }

    [Fact]
    public async Task GetFilteredAsync_ShouldIncludeWholeLastDayOfPeriod()
    {
        var (context, repo) = await CreateAsync();
        await using var _ = context;
        context.Transactions.AddRange(
            TestData.Transaction(1, 2, 10, new DateTime(2026, 2, 28)),
            TestData.Transaction(1, 2, 20, new DateTime(2026, 3, 1)),
            TestData.Transaction(1, 2, 30, new DateTime(2026, 3, 31, 15, 30, 0)),
            TestData.Transaction(1, 2, 40, new DateTime(2026, 4, 1)));
        await context.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(1, new DateTime(2026, 3, 1), new DateTime(2026, 3, 31), null, null);

        Assert.Equal(new[] { 20m, 30m }, result.Select(t => t.Amount).OrderBy(a => a));
    }

    [Fact]
    public async Task GetFilteredAsync_ShouldFilterByType()
    {
        var (context, repo) = await CreateAsync();
        await using var _ = context;
        context.Transactions.AddRange(
            TestData.Transaction(1, 1, 50000, new DateTime(2026, 3, 1)),
            TestData.Transaction(1, 2, 700, new DateTime(2026, 3, 2)));
        await context.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(1, null, null, null, TransactionType.Income);

        Assert.Equal(50000m, result.Single().Amount);
    }

    [Fact]
    public async Task GetFilteredAsync_ShouldReturnOnlyOwnTransactions_WithCategoryLoaded()
    {
        var (context, repo) = await CreateAsync();
        await using var _ = context;
        context.Transactions.AddRange(
            TestData.Transaction(1, 2, 100, new DateTime(2026, 3, 1)),
            TestData.Transaction(2, 4, 999, new DateTime(2026, 3, 1)));
        await context.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(1, null, null, null, null);

        var item = Assert.Single(result);
        Assert.Equal("Продукты", item.Category.Name);
    }

    [Fact]
    public async Task GetTotalsAsync_ShouldSumIncomeAndExpenseSeparately()
    {
        var (context, repo) = await CreateAsync();
        await using var _ = context;
        context.Transactions.AddRange(
            TestData.Transaction(1, 1, 50000, new DateTime(2026, 3, 1)),
            TestData.Transaction(1, 1, 1500.50m, new DateTime(2026, 3, 5)),
            TestData.Transaction(1, 2, 700.25m, new DateTime(2026, 3, 2)),
            TestData.Transaction(1, 3, 300, new DateTime(2026, 3, 3)),
            TestData.Transaction(2, 4, 9999, new DateTime(2026, 3, 3)));
        await context.SaveChangesAsync();

        var (income, expense) = await repo.GetTotalsAsync(1);

        Assert.Equal(51500.50m, income);
        Assert.Equal(1000.25m, expense);
    }
}

public class CategoryRepositoryTests
{
    [Fact]
    public async Task GetByUserAsync_ShouldReturnOnlyOwnCategories_IncomeFirst()
    {
        await using var context = TestData.CreateContext();
        var repo = new CategoryRepository(context);
        context.Categories.AddRange(
            TestData.Category(1, 1, "Продукты", TransactionType.Expense),
            TestData.Category(2, 1, "Зарплата", TransactionType.Income),
            TestData.Category(3, 2, "Чужая", TransactionType.Expense));
        await context.SaveChangesAsync();

        var result = await repo.GetByUserAsync(1);

        Assert.Equal(2, result.Count);
        Assert.Equal("Зарплата", result[0].Name);
    }

    [Fact]
    public async Task ExistsAsync_ShouldDetectDuplicate_ButIgnoreExcludedId()
    {
        await using var context = TestData.CreateContext();
        var repo = new CategoryRepository(context);
        context.Categories.Add(TestData.Category(1, 1, "Продукты", TransactionType.Expense));
        await context.SaveChangesAsync();

        Assert.True(await repo.ExistsAsync(1, "Продукты", TransactionType.Expense));
        Assert.False(await repo.ExistsAsync(1, "Продукты", TransactionType.Expense, excludeId: 1));
        Assert.False(await repo.ExistsAsync(1, "Продукты", TransactionType.Income));
        Assert.False(await repo.ExistsAsync(2, "Продукты", TransactionType.Expense));
    }

    [Fact]
    public async Task GetUsageCountsAsync_ShouldCountTransactionsPerCategory()
    {
        await using var context = TestData.CreateContext();
        var repo = new CategoryRepository(context);
        context.Categories.AddRange(
            TestData.Category(1, 1, "Используемая", TransactionType.Expense),
            TestData.Category(2, 1, "Пустая", TransactionType.Expense));
        context.Transactions.AddRange(
            TestData.Transaction(1, 1, 100, DateTime.Today),
            TestData.Transaction(1, 1, 200, DateTime.Today));
        await context.SaveChangesAsync();

        var usage = await repo.GetUsageCountsAsync(1);

        Assert.Equal(2, usage[1]);
        Assert.False(usage.ContainsKey(2));
        Assert.True(await repo.HasTransactionsAsync(1));
        Assert.False(await repo.HasTransactionsAsync(2));
    }
}
