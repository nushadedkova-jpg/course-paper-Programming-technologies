using System.Diagnostics;
using NexusKeeper.Core.Services;
using NexusKeeper.Models;

namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>Действия над операциями: добавить, изменить, удалить, работа с чеками.</summary>
public sealed class TransactionActions
{
    private readonly AppSession _session;

    public TransactionActions(AppSession session)
    {
        _session = session;
    }

    public async Task AddAsync(TransactionType type)
    {
        Ui.Title(type == TransactionType.Income ? "Новый доход" : "Новый расход");

        using var scope = _session.Services.Create();
        var all = await scope.Categories.GetAllAsync(_session.UserId);
        var categories = all.Where(c => c.Type == type).ToList();

        if (categories.Count == 0)
        {
            Ui.Warn("Нет категорий этого типа. Сначала создайте категорию.");
            return;
        }

        var category = Ui.Select("Категория:", categories, c => Ui.Esc(c.Name));
        var amount = Ui.AskAmount("Сумма, ₽:");
        var date = Ui.AskDate("Дата (дд.мм.гггг):", DateTime.Today);
        var description = Ui.AskText("Описание (Enter — пропустить):", 0, 500);

        var created = await scope.Transactions.AddAsync(_session.UserId, category.Id, amount, date, description);
        Ui.Success($"Добавлено: {Ui.Money(created.Amount)}, {created.Category.Name}");
    }

    public async Task EditAsync(Transaction transaction)
    {
        Ui.Title("Изменение операции");

        using var scope = _session.Services.Create();
        var all = await scope.Categories.GetAllAsync(_session.UserId);
        // Текущая категория стоит первой
        var categories = all.OrderByDescending(c => c.Id == transaction.CategoryId).ToList();

        var category = Ui.Select("Категория (первая — текущая):", categories, Ui.CategoryLabel);
        var amount = Ui.AskAmount("Сумма, ₽:", transaction.Amount);
        var date = Ui.AskDate("Дата (дд.мм.гггг):", transaction.Date);
        var description = Ui.AskText("Описание:", 0, 500, transaction.Description);

        await scope.Transactions.UpdateAsync(_session.UserId, transaction.Id, category.Id, amount, date, description);
        Ui.Success("Операция обновлена.");
    }

    public async Task DeleteAsync(Transaction transaction)
    {
        if (!Ui.Confirm("Удалить операцию и прикреплённый чек?")) return;

        using var scope = _session.Services.Create();
        await scope.Transactions.DeleteAsync(_session.UserId, transaction.Id);
        Ui.Success("Операция удалена.");
    }

    public async Task AttachReceiptAsync(Transaction transaction)
    {
        Ui.Info($"Форматы: {string.Join(", ", LocalReceiptStorage.AllowedExtensions)}, до 5 МБ");
        var path = Ui.AskText("Путь к файлу чека:", 1, 500).Trim('"');

        using var scope = _session.Services.Create();
        await scope.Transactions.AttachReceiptAsync(_session.UserId, transaction.Id, path);
        Ui.Success("Чек прикреплён.");
    }

    public void OpenReceipt(Transaction transaction)
    {
        using var scope = _session.Services.Create();
        var path = scope.Transactions.GetReceiptPath(transaction);

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception)
        {
            Ui.Warn($"Не удалось открыть файл автоматически: {path}");
        }
    }

    public async Task RemoveReceiptAsync(Transaction transaction)
    {
        if (!Ui.Confirm("Удалить чек?")) return;

        using var scope = _session.Services.Create();
        await scope.Transactions.RemoveReceiptAsync(_session.UserId, transaction.Id);
        Ui.Success("Чек удалён.");
    }
}
