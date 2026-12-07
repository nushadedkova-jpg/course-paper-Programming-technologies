namespace NexusKeeper.Models;

/// <summary>Финансовая операция пользователя.</summary>
public class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;

    /// <summary>Исходное имя файла чека (для отображения).</summary>
    public string? ReceiptFileName { get; set; }
    /// <summary>Имя файла чека в хранилище приложения.</summary>
    public string? ReceiptStoredName { get; set; }

    public bool HasReceipt => ReceiptStoredName is not null;

    public User User { get; set; } = null!;
    public Category Category { get; set; } = null!;
}
