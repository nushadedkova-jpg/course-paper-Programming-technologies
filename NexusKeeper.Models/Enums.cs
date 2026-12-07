namespace NexusKeeper.Models;

/// <summary>Тип операции (и категории): доход или расход.</summary>
public enum TransactionType
{
    Income = 0,
    Expense = 1
}

/// <summary>Поле сортировки истории операций.</summary>
public enum SortField
{
    Date,
    Amount,
    Category
}
