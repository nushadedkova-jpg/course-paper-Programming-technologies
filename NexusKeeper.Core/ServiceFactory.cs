using Microsoft.EntityFrameworkCore;
using NexusKeeper.Core.Services;
using NexusKeeper.Data;
using NexusKeeper.Data.Repositories;

namespace NexusKeeper.Core;

/// <summary>
/// Точка сборки приложения (composition root). Для каждого действия пользователя создаётся
/// свой <see cref="ServiceScope"/> с новым DbContext, поэтому ошибка в одном действии не портит следующие.
/// </summary>
public sealed class ServiceFactory
{
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly IReceiptStorage _receipts;
    private readonly IPasswordHasher _hasher = new PasswordHasher();

    public ServiceFactory(AppPaths paths)
    {
        _options = DatabaseOptions.ForSqlite(paths.DatabaseFile);
        _receipts = new LocalReceiptStorage(paths.ReceiptsDirectory);
    }

    /// <summary>Создаёт файл базы данных и таблицы при первом запуске.</summary>
    public async Task InitializeAsync()
    {
        await using var db = new AppDbContext(_options);
        await db.Database.EnsureCreatedAsync();
    }

    public ServiceScope Create() => new(_options, _receipts, _hasher);
}

public sealed class ServiceScope : IDisposable
{
    private readonly AppDbContext _db;

    public IAuthService Auth { get; }
    public ICategoryService Categories { get; }
    public ITransactionService Transactions { get; }
    public IReportService Reports { get; }

    public ServiceScope(DbContextOptions<AppDbContext> options, IReceiptStorage receipts, IPasswordHasher hasher)
    {
        _db = new AppDbContext(options);

        var users = new UserRepository(_db);
        var categories = new CategoryRepository(_db);
        var transactions = new TransactionRepository(_db);

        Auth = new AuthService(users, categories, hasher);
        Categories = new CategoryService(categories);
        Transactions = new TransactionService(transactions, categories, receipts);
        Reports = new ReportService(transactions);
    }

    public void Dispose() => _db.Dispose();
}
