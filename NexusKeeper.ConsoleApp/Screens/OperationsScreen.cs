using NexusKeeper.Models;
using Spectre.Console;

namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>История операций: поиск, фильтры, сортировка, страницы, действия над операцией.</summary>
public sealed class OperationsScreen : Screen
{
    private const string OpenItem = "Открыть операцию";
    private const string NextItem = "Следующая страница";
    private const string PrevItem = "Предыдущая страница";
    private const string FilterItem = "Поиск и фильтры";
    private const string SortItem = "Сортировка";
    private const string ResetItem = "Сбросить поиск и фильтры";
    private const string BackItem = "Назад";

    private const string EditAction = "Изменить";
    private const string DeleteAction = "Удалить";
    private const string AttachAction = "Прикрепить чек";
    private const string ReplaceAction = "Заменить чек";
    private const string OpenReceiptAction = "Открыть чек";
    private const string RemoveReceiptAction = "Удалить чек";

    private static readonly (string Label, SortField Field, bool Descending)[] SortOptions =
    {
        ("Дата: сначала новые", SortField.Date, true),
        ("Дата: сначала старые", SortField.Date, false),
        ("Сумма: по убыванию", SortField.Amount, true),
        ("Сумма: по возрастанию", SortField.Amount, false),
        ("Категория: А → Я", SortField.Category, false),
        ("Категория: Я → А", SortField.Category, true)
    };

    private static readonly Category AllCategories = new() { Id = 0, Name = "Все категории" };

    private readonly TransactionFilter _filter = new();
    private readonly TransactionActions _actions;

    public OperationsScreen(AppSession session) : base(session)
    {
        _actions = new TransactionActions(session);
    }

    public override string Title => "Операции";

    public override async Task RunAsync()
    {
        while (true)
        {
            Header();

            PagedResult<Transaction>? page = null;
            var loaded = await ErrorGuard.RunAsync(async () =>
            {
                using var scope = Session.Services.Create();
                page = await scope.Transactions.QueryAsync(Session.UserId, _filter);
            });
            if (!loaded || page is null) return;

            _filter.Page = page.Page;
            Render(page);

            var items = new List<string>();
            if (page.Items.Count > 0) items.Add(OpenItem);
            if (page.Page < page.TotalPages) items.Add(NextItem);
            if (page.Page > 1) items.Add(PrevItem);
            items.Add(FilterItem);
            items.Add(SortItem);
            if (!_filter.IsEmpty) items.Add(ResetItem);
            items.Add(BackItem);

            var choice = Ui.Menu("Что дальше?", items);
            if (choice == BackItem) return;

            var current = page;
            await ErrorGuard.RunAsync(() => HandleAsync(choice, current));
        }
    }

    private async Task HandleAsync(string choice, PagedResult<Transaction> page)
    {
        switch (choice)
        {
            case OpenItem:
                var selected = Ui.Select("Выберите операцию:", page.Items,
                    t => $"{Ui.Date(t.Date)}  {Ui.Esc(t.Category.Name)}  {Ui.Money(t.Amount)}  {Ui.Esc(Ui.Truncate(t.Description, 25))}");
                await OperationMenuAsync(selected);
                break;
            case NextItem:
                _filter.Page++;
                break;
            case PrevItem:
                _filter.Page--;
                break;
            case FilterItem:
                await ConfigureFilterAsync();
                break;
            case SortItem:
                ConfigureSort();
                break;
            case ResetItem:
                _filter.Reset();
                break;
        }
    }

    private void Render(PagedResult<Transaction> page)
    {
        Ui.Info($"Фильтры: {DescribeFilter()} · Сортировка: {DescribeSort()}");

        if (page.Items.Count == 0)
        {
            Ui.Info("Операции не найдены.");
            return;
        }

        AnsiConsole.Write(Ui.TransactionsTable(page.Items));
        Ui.Info($"Страница {page.Page} из {page.TotalPages} · всего операций: {page.TotalCount}");
    }

    private string DescribeFilter()
    {
        if (_filter.IsEmpty) return "нет";

        var parts = new List<string>();
        if (_filter.From.HasValue) parts.Add($"с {Ui.Date(_filter.From.Value)}");
        if (_filter.To.HasValue) parts.Add($"по {Ui.Date(_filter.To.Value)}");
        if (_filter.CategoryId.HasValue) parts.Add("категория выбрана");
        if (_filter.Type.HasValue) parts.Add(_filter.Type == TransactionType.Income ? "только доходы" : "только расходы");
        if (!string.IsNullOrWhiteSpace(_filter.Search)) parts.Add($"поиск «{_filter.Search}»");
        return string.Join(", ", parts);
    }

    private string DescribeSort() =>
        SortOptions.First(o => o.Field == _filter.SortBy && o.Descending == _filter.Descending).Label;

    private async Task ConfigureFilterAsync()
    {
        Ui.Info("Пустой ввод — без ограничения.");

        var search = Ui.AskText("Искать в описании и категории:", 0, 100);

        DateTime? from, to;
        while (true)
        {
            from = Ui.AskOptionalDate("С даты (дд.мм.гггг):");
            to = Ui.AskOptionalDate("По дату (дд.мм.гггг):");
            if (!from.HasValue || !to.HasValue || from <= to) break;
            Ui.Error("Начало периода не может быть позже конца.");
        }

        using var scope = Session.Services.Create();
        var categories = await scope.Categories.GetAllAsync(Session.UserId);
        var category = Ui.Select("Категория:", categories.Prepend(AllCategories),
            c => c.Id == 0 ? c.Name : Ui.CategoryLabel(c));

        var type = Ui.Select("Тип:",
            new (string Label, TransactionType? Type)[]
            {
                ("Все", null), ("Только доходы", TransactionType.Income), ("Только расходы", TransactionType.Expense)
            },
            o => o.Label);

        _filter.Search = string.IsNullOrWhiteSpace(search) ? null : search;
        _filter.From = from;
        _filter.To = to;
        _filter.CategoryId = category.Id == 0 ? null : category.Id;
        _filter.Type = type.Type;
        _filter.Page = 1;
    }

    private void ConfigureSort()
    {
        var picked = Ui.Select("Сортировать:", SortOptions, o => o.Label);
        _filter.SortBy = picked.Field;
        _filter.Descending = picked.Descending;
        _filter.Page = 1;
    }

    private async Task OperationMenuAsync(Transaction transaction)
    {
        Header();
        AnsiConsole.Write(Ui.TransactionsTable(new[] { transaction }));
        if (transaction.HasReceipt)
            Ui.Info($"Чек: {transaction.ReceiptFileName}");

        var items = new List<string> { EditAction, DeleteAction };
        if (transaction.HasReceipt)
            items.AddRange(new[] { ReplaceAction, OpenReceiptAction, RemoveReceiptAction });
        else
            items.Add(AttachAction);
        items.Add(BackItem);

        switch (Ui.Menu("Действие:", items))
        {
            case EditAction:
                await _actions.EditAsync(transaction);
                break;
            case DeleteAction:
                await _actions.DeleteAsync(transaction);
                break;
            case AttachAction:
            case ReplaceAction:
                await _actions.AttachReceiptAsync(transaction);
                break;
            case OpenReceiptAction:
                _actions.OpenReceipt(transaction);
                break;
            case RemoveReceiptAction:
                await _actions.RemoveReceiptAsync(transaction);
                break;
        }
    }
}
