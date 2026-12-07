using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;

namespace NexusKeeper.Core.Services;

public interface IReportService
{
    Task<BalanceSummary> GetBalanceAsync(int userId);
    Task<PeriodReport> BuildAsync(int userId, DateTime from, DateTime to);
}

public class ReportService : IReportService
{
    private readonly ITransactionRepository _transactions;

    public ReportService(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    public async Task<BalanceSummary> GetBalanceAsync(int userId)
    {
        var (income, expense) = await _transactions.GetTotalsAsync(userId);
        return new BalanceSummary { TotalIncome = income, TotalExpense = expense };
    }

    public async Task<PeriodReport> BuildAsync(int userId, DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
            throw new BusinessRuleException("Дата начала периода не может быть позже даты окончания.");

        var items = await _transactions.GetFilteredAsync(userId, from, to, null, null);

        var income = items.Where(t => t.Category.Type == TransactionType.Income).Sum(t => t.Amount);
        var expense = items.Where(t => t.Category.Type == TransactionType.Expense).Sum(t => t.Amount);

        var categories = items
            .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Category.Type })
            .Select(g =>
            {
                var total = g.Sum(t => t.Amount);
                var typeTotal = g.Key.Type == TransactionType.Income ? income : expense;
                return new CategorySummary
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.Name,
                    Type = g.Key.Type,
                    Total = total,
                    Operations = g.Count(),
                    Percent = typeTotal == 0 ? 0 : Math.Round(total / typeTotal * 100, 1)
                };
            })
            .OrderBy(c => c.Type)
            .ThenByDescending(c => c.Total)
            .ToList();

        return new PeriodReport
        {
            From = from.Date,
            To = to.Date,
            TotalIncome = income,
            TotalExpense = expense,
            Categories = categories
        };
    }
}
