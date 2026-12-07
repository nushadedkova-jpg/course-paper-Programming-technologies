using Moq;
using NexusKeeper.Core;
using NexusKeeper.Core.Services;
using NexusKeeper.Data;
using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;
using Xunit;

namespace NexusKeeper.Tests;

/// <summary>Сервисы на реальных репозиториях и базе в памяти.</summary>
public class TransactionServiceTests
{
    private static async Task<(AppDbContext Db, TransactionService Service)> CreateAsync()
    {
        var db = TestData.CreateContext();
        db.Users.AddRange(TestData.User(1), TestData.User(2, "other@test.com"));
        db.Categories.AddRange(
            TestData.Category(1, 1, "Зарплата", TransactionType.Income),
            TestData.Category(2, 1, "Продукты", TransactionType.Expense),
            TestData.Category(3, 1, "Транспорт", TransactionType.Expense),
            TestData.Category(9, 2, "Чужая", TransactionType.Expense));
        await db.SaveChangesAsync();

        var service = new TransactionService(
            new TransactionRepository(db), new CategoryRepository(db), new Mock<IReceiptStorage>().Object);
        return (db, service);
    }

    [Fact]
    public async Task QueryAsync_SearchShouldIgnoreCase_ForCyrillic()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        await service.AddAsync(1, 2, 100, new DateTime(2026, 3, 1), "Покупки в МАГНИТЕ");
        await service.AddAsync(1, 2, 200, new DateTime(2026, 3, 2), "Кафе");

        var result = await service.QueryAsync(1, new TransactionFilter { Search = "магнит" });

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(100m, result.Items.Single().Amount);
    }

    [Fact]
    public async Task QueryAsync_ShouldSortByAmount_Ascending()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        foreach (var amount in new[] { 300m, 100m, 200m })
            await service.AddAsync(1, 2, amount, new DateTime(2026, 3, 1), "x");

        var result = await service.QueryAsync(1, new TransactionFilter { SortBy = SortField.Amount, Descending = false });

        Assert.Equal(new[] { 100m, 200m, 300m }, result.Items.Select(t => t.Amount));
    }

    [Fact]
    public async Task QueryAsync_ShouldSortByDate_NewestFirstByDefault()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        await service.AddAsync(1, 2, 1, new DateTime(2026, 1, 1), "old");
        await service.AddAsync(1, 2, 2, new DateTime(2026, 3, 1), "new");

        var result = await service.QueryAsync(1, new TransactionFilter());

        Assert.Equal("new", result.Items.First().Description);
    }

    [Fact]
    public async Task QueryAsync_ShouldPaginate()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        for (var i = 0; i < 25; i++)
            await service.AddAsync(1, 2, 10 + i, new DateTime(2026, 1, 1).AddDays(i), "x");

        var result = await service.QueryAsync(1, new TransactionFilter { Page = 3, PageSize = 10 });

        Assert.Equal(25, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(5, result.Items.Count);
    }

    [Fact]
    public async Task QueryAsync_ShouldClampPage_WhenBeyondLast()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        await service.AddAsync(1, 2, 10, DateTime.Today, "x");

        var result = await service.QueryAsync(1, new TransactionFilter { Page = 99, PageSize = 10 });

        Assert.Equal(1, result.Page);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task QueryAsync_ShouldThrow_WhenPeriodIsInverted()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.QueryAsync(1,
            new TransactionFilter { From = new DateTime(2026, 5, 1), To = new DateTime(2026, 4, 1) }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task AddAsync_ShouldThrow_WhenAmountIsNotPositive(int amount)
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.AddAsync(1, 2, amount, DateTime.Today, "x"));
    }

    [Fact]
    public async Task AddAsync_ShouldThrow_WhenCategoryBelongsToAnotherUser()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.AddAsync(1, 9, 100, DateTime.Today, "x"));
    }

    [Fact]
    public async Task AddAsync_ShouldRoundAmountAndTrimDescription()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        var created = await service.AddAsync(1, 2, 10.456m, new DateTime(2026, 3, 1, 14, 0, 0), "  обед  ");

        Assert.Equal(10.46m, created.Amount);
        Assert.Equal("обед", created.Description);
        Assert.Equal(new DateTime(2026, 3, 1), created.Date);
        Assert.Equal("Продукты", created.Category.Name);
    }

    [Fact]
    public async Task UpdateAsync_ShouldChangeCategoryAndAmount()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        var created = await service.AddAsync(1, 2, 100, new DateTime(2026, 3, 1), "x");

        await service.UpdateAsync(1, created.Id, 3, 250, new DateTime(2026, 3, 2), "такси");

        var result = await service.QueryAsync(1, new TransactionFilter());
        var item = result.Items.Single();
        Assert.Equal(3, item.CategoryId);
        Assert.Equal(250m, item.Amount);
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrow_WhenTransactionBelongsToAnotherUser()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        db.Transactions.Add(TestData.Transaction(2, 9, 100, DateTime.Today));
        await db.SaveChangesAsync();
        var foreignId = db.Transactions.Single().Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(1, foreignId));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveReceiptFile()
    {
        var (db, _) = await CreateAsync();
        await using var __ = db;
        var storage = new Mock<IReceiptStorage>();
        storage.Setup(s => s.Save(It.IsAny<string>())).Returns("stored.pdf");
        var service = new TransactionService(new TransactionRepository(db), new CategoryRepository(db), storage.Object);
        var created = await service.AddAsync(1, 2, 100, DateTime.Today, "x");
        var file = Path.GetTempFileName();

        try
        {
            await service.AttachReceiptAsync(1, created.Id, file);
            await service.DeleteAsync(1, created.Id);
        }
        finally
        {
            File.Delete(file);
        }

        storage.Verify(s => s.Delete("stored.pdf"), Times.Once);
    }
}

public class CategoryServiceTests
{
    private static async Task<(AppDbContext Db, CategoryService Service)> CreateAsync()
    {
        var db = TestData.CreateContext();
        db.Categories.Add(TestData.Category(1, 1, "Продукты", TransactionType.Expense));
        db.Categories.Add(TestData.Category(2, 1, "Зарплата", TransactionType.Income));
        await db.SaveChangesAsync();
        return (db, new CategoryService(new CategoryRepository(db)));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenDuplicate()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(1, " Продукты ", TransactionType.Expense));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_ShouldThrow_WhenNameIsEmpty(string name)
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(1, name, TransactionType.Expense));
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrow_WhenCategoryHasTransactions()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        db.Transactions.Add(TestData.Transaction(1, 1, 100, DateTime.Today));
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(1, 1));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveUnusedCategory()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await service.DeleteAsync(1, 1);

        Assert.DoesNotContain(await service.GetAllAsync(1), c => c.Id == 1);
    }

    [Fact]
    public async Task UpdateAsync_ShouldNotAllowTypeChange_WhenCategoryHasTransactions()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;
        db.Transactions.Add(TestData.Transaction(1, 1, 100, DateTime.Today));
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateAsync(1, 1, "Продукты", TransactionType.Income));
    }

    [Fact]
    public async Task UpdateAsync_ShouldRename()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        await service.UpdateAsync(1, 1, "Еда", TransactionType.Expense);

        Assert.Contains(await service.GetAllAsync(1), c => c.Name == "Еда");
    }
}

public class AuthServiceTests
{
    private static (AppDbContext Db, AuthService Service) Create()
    {
        var db = TestData.CreateContext();
        return (db, new AuthService(new UserRepository(db), new CategoryRepository(db), new PasswordHasher()));
    }

    [Fact]
    public async Task RegisterAsync_ShouldHashPassword_AndCreateDefaultCategories()
    {
        var (db, service) = Create();
        await using var _ = db;

        var user = await service.RegisterAsync("Иван Петров", "Ivan@Test.com", "secret123");

        Assert.Equal("ivan@test.com", user.Email);
        Assert.DoesNotContain("secret123", user.PasswordHash);
        Assert.NotEmpty(db.Categories.Where(c => c.UserId == user.Id));
    }

    [Fact]
    public async Task RegisterAsync_ShouldThrow_WhenEmailAlreadyUsed()
    {
        var (db, service) = Create();
        await using var _ = db;
        await service.RegisterAsync("Иван Петров", "ivan@test.com", "secret123");

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RegisterAsync("Другой Иван", "IVAN@test.com", "secret456"));
    }

    [Theory]
    [InlineData("И", "a@b.co", "secret123")]
    [InlineData("Иван", "not-an-email", "secret123")]
    [InlineData("Иван", "a@b.co", "123")]
    public async Task RegisterAsync_ShouldThrow_OnInvalidInput(string name, string email, string password)
    {
        var (db, service) = Create();
        await using var _ = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.RegisterAsync(name, email, password));
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnUser_ForCorrectCredentials()
    {
        var (db, service) = Create();
        await using var _ = db;
        await service.RegisterAsync("Иван Петров", "ivan@test.com", "secret123");

        var user = await service.LoginAsync(" IVAN@test.com ", "secret123");

        Assert.Equal("Иван Петров", user.FullName);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrow_ForWrongPassword()
    {
        var (db, service) = Create();
        await using var _ = db;
        await service.RegisterAsync("Иван Петров", "ivan@test.com", "secret123");

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LoginAsync("ivan@test.com", "wrong"));
    }
}

public class ReportServiceTests
{
    private static Transaction Tx(Category category, decimal amount) => new()
    {
        UserId = 1, CategoryId = category.Id, Category = category, Amount = amount, Date = new DateTime(2026, 3, 10)
    };

    [Fact]
    public async Task BuildAsync_ShouldCalculateTotalsAndCategoryShares()
    {
        var salary = TestData.Category(1, 1, "Зарплата", TransactionType.Income);
        var food = TestData.Category(2, 1, "Продукты", TransactionType.Expense);
        var taxi = TestData.Category(3, 1, "Транспорт", TransactionType.Expense);

        var repo = new Mock<ITransactionRepository>();
        repo.Setup(r => r.GetFilteredAsync(1, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), null, null))
            .ReturnsAsync(new List<Transaction> { Tx(salary, 1000), Tx(food, 300), Tx(food, 100), Tx(taxi, 100) });
        var service = new ReportService(repo.Object);

        var report = await service.BuildAsync(1, new DateTime(2026, 3, 1), new DateTime(2026, 3, 31));

        Assert.Equal(1000m, report.TotalIncome);
        Assert.Equal(500m, report.TotalExpense);
        Assert.Equal(500m, report.Balance);

        var foodRow = report.Categories.Single(c => c.CategoryName == "Продукты");
        Assert.Equal(400m, foodRow.Total);
        Assert.Equal(2, foodRow.Operations);
        Assert.Equal(80m, foodRow.Percent);
        Assert.Equal("Продукты", report.Categories.First(c => c.Type == TransactionType.Expense).CategoryName);
    }

    [Fact]
    public async Task BuildAsync_ShouldThrow_WhenPeriodIsInverted()
    {
        var service = new ReportService(new Mock<ITransactionRepository>().Object);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.BuildAsync(1, new DateTime(2026, 5, 1), new DateTime(2026, 4, 1)));
    }

    [Fact]
    public async Task GetBalanceAsync_ShouldSubtractExpensesFromIncome()
    {
        var repo = new Mock<ITransactionRepository>();
        repo.Setup(r => r.GetTotalsAsync(1)).ReturnsAsync((5000m, 1250.50m));
        var service = new ReportService(repo.Object);

        var balance = await service.GetBalanceAsync(1);

        Assert.Equal(3749.50m, balance.Balance);
    }
}
