namespace NexusKeeper.Models;

/// <summary>Параметры поиска, фильтрации, сортировки и пагинации истории операций.</summary>
public class TransactionFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? CategoryId { get; set; }
    public TransactionType? Type { get; set; }
    public string? Search { get; set; }
    public SortField SortBy { get; set; } = SortField.Date;
    public bool Descending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;

    public bool IsEmpty =>
        !From.HasValue && !To.HasValue && !CategoryId.HasValue && !Type.HasValue
        && string.IsNullOrWhiteSpace(Search);

    public void Reset()
    {
        From = null;
        To = null;
        CategoryId = null;
        Type = null;
        Search = null;
        Page = 1;
    }
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class BalanceSummary
{
    public decimal TotalIncome { get; init; }
    public decimal TotalExpense { get; init; }
    public decimal Balance => TotalIncome - TotalExpense;
}

public class CategorySummary
{
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public TransactionType Type { get; init; }
    public decimal Total { get; init; }
    public int Operations { get; init; }
    /// <summary>Доля категории внутри своего типа (доходы/расходы), %.</summary>
    public decimal Percent { get; init; }
}

public class PeriodReport
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public decimal TotalIncome { get; init; }
    public decimal TotalExpense { get; init; }
    public decimal Balance => TotalIncome - TotalExpense;
    public IReadOnlyList<CategorySummary> Categories { get; init; } = Array.Empty<CategorySummary>();
}
