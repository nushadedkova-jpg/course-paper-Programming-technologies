using NexusKeeper.ConsoleApp.Screens;
using NexusKeeper.Core;
using NexusKeeper.Models;
using Serilog;
using Spectre.Console;

namespace NexusKeeper.ConsoleApp;

/// <summary>Главный цикл: вход и главное меню.</summary>
public sealed class App
{
    private const string AddIncome = "Добавить доход";
    private const string AddExpense = "Добавить расход";
    private const string Operations = "Операции";
    private const string Categories = "Категории";
    private const string Reports = "Отчёт за период";
    private const string SignOut = "Сменить пользователя";
    private const string Quit = "Выход";

    private readonly AppSession _session;

    public App(ServiceFactory services)
    {
        _session = new AppSession(services);
    }

    public async Task RunAsync()
    {
        while (!_session.ExitRequested)
        {
            if (_session.User is null)
                await new AuthScreen(_session).RunAsync();
            else
                await HomeAsync();
        }
    }

    private async Task HomeAsync()
    {
        Ui.Title($"Главная · {_session.User!.FullName}");
        await ErrorGuard.RunAsync(ShowSummaryAsync);

        var choice = Ui.Menu("Что делаем?",
            new[] { AddIncome, AddExpense, Operations, Categories, Reports, SignOut, Quit });

        switch (choice)
        {
            case AddIncome:
                await ErrorGuard.RunAsync(() => new TransactionActions(_session).AddAsync(TransactionType.Income));
                break;
            case AddExpense:
                await ErrorGuard.RunAsync(() => new TransactionActions(_session).AddAsync(TransactionType.Expense));
                break;
            case Operations:
                await new OperationsScreen(_session).RunAsync();
                break;
            case Categories:
                await new CategoriesScreen(_session).RunAsync();
                break;
            case Reports:
                await new ReportsScreen(_session).RunAsync();
                break;
            case SignOut:
                Log.Information("Пользователь {UserId} вышел из аккаунта", _session.UserId);
                _session.SignOut();
                break;
            default:
                _session.ExitRequested = true;
                break;
        }
    }

    /// <summary>Баланс и пять последних операций.</summary>
    private async Task ShowSummaryAsync()
    {
        using var scope = _session.Services.Create();
        var balance = await scope.Reports.GetBalanceAsync(_session.UserId);
        var recent = await scope.Transactions.QueryAsync(_session.UserId, new TransactionFilter { PageSize = 5 });

        AnsiConsole.MarkupLine($"Баланс: [bold]{Ui.Money(balance.Balance)}[/]");
        AnsiConsole.MarkupLine($"Доходы: {Ui.Money(balance.TotalIncome)} · Расходы: {Ui.Money(balance.TotalExpense)}");

        if (recent.Items.Count == 0)
        {
            Ui.Info("Операций пока нет. Добавьте первый доход или расход.");
            return;
        }

        AnsiConsole.Write(Ui.TransactionsTable(recent.Items));
    }
}
