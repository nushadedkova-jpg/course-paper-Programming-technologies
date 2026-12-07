using NexusKeeper.Models;
using Spectre.Console;

namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>Отчёт за выбранный период.</summary>
public sealed class ReportsScreen : Screen
{
    private const string ThisMonth = "Этот месяц";
    private const string PrevMonth = "Прошлый месяц";
    private const string Last30 = "Последние 30 дней";
    private const string ThisYear = "Этот год";
    private const string Custom = "Свой период";
    private const string BackItem = "Назад";

    public ReportsScreen(AppSession session) : base(session) { }

    public override string Title => "Отчёт за период";

    public override async Task RunAsync()
    {
        while (true)
        {
            Header();
            var choice = Ui.Menu("Период:", new[] { ThisMonth, PrevMonth, Last30, ThisYear, Custom, BackItem });
            if (choice == BackItem) return;

            await ErrorGuard.RunAsync(() => ShowAsync(choice));
        }
    }

    private async Task ShowAsync(string choice)
    {
        var (from, to) = GetPeriod(choice);

        using var scope = Session.Services.Create();
        var report = await scope.Reports.BuildAsync(Session.UserId, from, to);
        Render(report);
    }

    private static (DateTime From, DateTime To) GetPeriod(string choice)
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        switch (choice)
        {
            case ThisMonth:
                return (monthStart, today);
            case PrevMonth:
                return (monthStart.AddMonths(-1), monthStart.AddDays(-1));
            case Last30:
                return (today.AddDays(-29), today);
            case ThisYear:
                return (new DateTime(today.Year, 1, 1), today);
        }

        while (true)
        {
            var from = Ui.AskDate("Начало (дд.мм.гггг):", monthStart);
            var to = Ui.AskDate("Конец (дд.мм.гггг):", today);
            if (from <= to) return (from, to);
            Ui.Error("Начало периода не может быть позже конца.");
        }
    }

    private static void Render(PeriodReport report)
    {
        Ui.Info($"Период: {Ui.Date(report.From)} — {Ui.Date(report.To)}");
        AnsiConsole.MarkupLine($"Доходы: {Ui.Money(report.TotalIncome)}");
        AnsiConsole.MarkupLine($"Расходы: {Ui.Money(report.TotalExpense)}");
        AnsiConsole.MarkupLine($"Итого: [bold]{Ui.Money(report.Balance)}[/]");

        if (report.Categories.Count == 0)
        {
            Ui.Info("За этот период операций нет.");
            return;
        }

        RenderTable("Расходы по категориям", report.Categories, TransactionType.Expense);
        RenderTable("Доходы по категориям", report.Categories, TransactionType.Income);
    }

    private static void RenderTable(string title, IEnumerable<CategorySummary> all, TransactionType type)
    {
        var rows = all.Where(c => c.Type == type).ToList();
        if (rows.Count == 0) return;

        AnsiConsole.MarkupLine($"\n[bold]{title}[/]");
        var table = Ui.NewTable("Категория", "Операций", "Сумма", "Доля");
        for (var i = 1; i < 4; i++)
            table.Columns[i].RightAligned();

        foreach (var r in rows)
            table.AddRow(Ui.Esc(r.CategoryName), r.Operations.ToString(), Ui.Money(r.Total), $"{r.Percent:0.#}%");

        AnsiConsole.Write(table);
    }
}
