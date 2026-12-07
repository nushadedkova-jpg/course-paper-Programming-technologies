using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;

namespace NexusKeeper.Core.Services;

public interface ITransactionService
{
    Task<PagedResult<Transaction>> QueryAsync(int userId, TransactionFilter filter);
    Task<Transaction> AddAsync(int userId, int categoryId, decimal amount, DateTime date, string? description);
    Task UpdateAsync(int userId, int transactionId, int categoryId, decimal amount, DateTime date, string? description);
    Task DeleteAsync(int userId, int transactionId);
    Task AttachReceiptAsync(int userId, int transactionId, string filePath);
    Task RemoveReceiptAsync(int userId, int transactionId);
    string GetReceiptPath(Transaction transaction);
}

public class TransactionService : ITransactionService
{
    public const decimal MaxAmount = 1_000_000_000_000m;

    private readonly ITransactionRepository _transactions;
    private readonly ICategoryRepository _categories;
    private readonly IReceiptStorage _receipts;

    public TransactionService(ITransactionRepository transactions, ICategoryRepository categories, IReceiptStorage receipts)
    {
        _transactions = transactions;
        _categories = categories;
        _receipts = receipts;
    }

    public async Task<PagedResult<Transaction>> QueryAsync(int userId, TransactionFilter filter)
    {
        if (filter.From.HasValue && filter.To.HasValue && filter.From.Value.Date > filter.To.Value.Date)
            throw new BusinessRuleException("Дата начала периода не может быть позже даты окончания.");

        var list = await _transactions.GetFilteredAsync(userId, filter.From, filter.To, filter.CategoryId, filter.Type);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = filter.Search.Trim();
            list = list.Where(t =>
                    t.Description.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                    t.Category.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }

        IEnumerable<Transaction> sorted = filter.SortBy switch
        {
            SortField.Amount => filter.Descending
                ? list.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Date)
                : list.OrderBy(t => t.Amount).ThenBy(t => t.Date),
            SortField.Category => filter.Descending
                ? list.OrderByDescending(t => t.Category.Name).ThenByDescending(t => t.Date)
                : list.OrderBy(t => t.Category.Name).ThenBy(t => t.Date),
            _ => filter.Descending
                ? list.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
                : list.OrderBy(t => t.Date).ThenBy(t => t.Id)
        };

        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var total = list.Count;
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var page = Math.Max(1, filter.Page);
        if (totalPages > 0 && page > totalPages) page = totalPages;

        return new PagedResult<Transaction>
        {
            Items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<Transaction> AddAsync(int userId, int categoryId, decimal amount, DateTime date, string? description)
    {
        var (cleanAmount, cleanDate, cleanDescription) = Validate(amount, date, description);
        var category = await FindOwnCategoryAsync(userId, categoryId);

        var transaction = new Transaction
        {
            UserId = userId,
            CategoryId = category.Id,
            Amount = cleanAmount,
            Date = cleanDate,
            Description = cleanDescription
        };
        await _transactions.AddAsync(transaction);
        return await _transactions.GetByIdAsync(transaction.Id) ?? transaction;
    }

    public async Task UpdateAsync(int userId, int transactionId, int categoryId, decimal amount, DateTime date, string? description)
    {
        var transaction = await FindOwnAsync(userId, transactionId);
        var (cleanAmount, cleanDate, cleanDescription) = Validate(amount, date, description);
        var category = await FindOwnCategoryAsync(userId, categoryId);

        transaction.Category = category;
        transaction.CategoryId = category.Id;
        transaction.Amount = cleanAmount;
        transaction.Date = cleanDate;
        transaction.Description = cleanDescription;
        await _transactions.UpdateAsync(transaction);
    }

    public async Task DeleteAsync(int userId, int transactionId)
    {
        var transaction = await FindOwnAsync(userId, transactionId);
        if (transaction.ReceiptStoredName is not null)
            _receipts.Delete(transaction.ReceiptStoredName);

        await _transactions.DeleteAsync(transactionId);
    }

    public async Task AttachReceiptAsync(int userId, int transactionId, string filePath)
    {
        var transaction = await FindOwnAsync(userId, transactionId);
        var oldStoredName = transaction.ReceiptStoredName;

        transaction.ReceiptStoredName = _receipts.Save(filePath);
        transaction.ReceiptFileName = Path.GetFileName(filePath.Trim().Trim('"'));
        await _transactions.UpdateAsync(transaction);

        if (oldStoredName is not null)
            _receipts.Delete(oldStoredName);
    }

    public async Task RemoveReceiptAsync(int userId, int transactionId)
    {
        var transaction = await FindOwnAsync(userId, transactionId);
        if (transaction.ReceiptStoredName is null)
            throw new BusinessRuleException("У операции нет прикреплённого чека.");

        _receipts.Delete(transaction.ReceiptStoredName);
        transaction.ReceiptStoredName = null;
        transaction.ReceiptFileName = null;
        await _transactions.UpdateAsync(transaction);
    }

    public string GetReceiptPath(Transaction transaction)
    {
        if (transaction.ReceiptStoredName is null)
            throw new BusinessRuleException("У операции нет прикреплённого чека.");

        var path = _receipts.GetFullPath(transaction.ReceiptStoredName);
        return File.Exists(path) ? path : throw new BusinessRuleException("Файл чека не найден на диске.");
    }

    private static (decimal Amount, DateTime Date, string Description) Validate(decimal amount, DateTime date, string? description)
    {
        if (amount <= 0 || amount > MaxAmount)
            throw new BusinessRuleException("Сумма должна быть больше нуля.");
        if (date.Year < 1990 || date.Year > 2100)
            throw new BusinessRuleException("Укажите корректную дату.");

        var text = (description ?? string.Empty).Trim();
        if (text.Length > 500)
            throw new BusinessRuleException("Описание — не более 500 символов.");

        return (decimal.Round(amount, 2), date.Date, text);
    }

    private async Task<Transaction> FindOwnAsync(int userId, int transactionId)
    {
        var transaction = await _transactions.GetByIdAsync(transactionId);
        return transaction is not null && transaction.UserId == userId
            ? transaction
            : throw new BusinessRuleException("Операция не найдена.");
    }

    private async Task<Category> FindOwnCategoryAsync(int userId, int categoryId)
    {
        var category = await _categories.GetByIdAsync(categoryId);
        return category is not null && category.UserId == userId
            ? category
            : throw new BusinessRuleException("Указанная категория не найдена.");
    }
}
