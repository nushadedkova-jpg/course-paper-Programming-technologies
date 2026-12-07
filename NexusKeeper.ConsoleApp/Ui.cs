using System.Globalization;
using NexusKeeper.Models;
using Spectre.Console;

namespace NexusKeeper.ConsoleApp;

/// <summary>Вывод, форматирование и ввод данных с проверкой.</summary>
public static class Ui
{
    public static readonly CultureInfo Ru = new("ru-RU");

    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    // Форматирование

    public static string Money(decimal value) => value.ToString("N2", Ru) + " ₽";
    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Ru);
    public static string TypeName(TransactionType type) => type == TransactionType.Income ? "Доход" : "Расход";
    public static string Esc(string? text) => Markup.Escape(text ?? string.Empty);

    public static string CategoryLabel(Category category) =>
        $"{Esc(category.Name)} ({TypeName(category.Type).ToLowerInvariant()})";

    public static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..(max - 1)] + "…";

    // Сообщения

    public static void Title(string text)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule(Esc(text)).LeftJustified());
    }

    public static void Error(string message) => AnsiConsole.MarkupLine($"[red]Ошибка:[/] {Esc(message)}");
    public static void Warn(string message) => AnsiConsole.MarkupLine($"[yellow]{Esc(message)}[/]");
    public static void Success(string message) => AnsiConsole.MarkupLine($"[green]{Esc(message)}[/]");
    public static void Info(string message) => AnsiConsole.MarkupLine($"[grey]{Esc(message)}[/]");

    // Таблицы

    public static Table NewTable(params string[] columns)
    {
        var table = new Table().Border(TableBorder.Simple);
        foreach (var name in columns)
            table.AddColumn(name);
        return table;
    }

    public static Table TransactionsTable(IEnumerable<Transaction> items)
    {
        var table = NewTable("Дата", "Категория", "Описание", "Сумма", "Чек");
        table.Columns[3].RightAligned();

        foreach (var t in items)
        {
            var sign = t.Category.Type == TransactionType.Income ? "+" : "−";
            table.AddRow(
                Date(t.Date),
                Esc(t.Category.Name),
                Esc(Truncate(t.Description, 30)),
                sign + Money(t.Amount),
                t.HasReceipt ? "есть" : string.Empty);
        }

        return table;
    }

    // Меню

    public static T Select<T>(string title, IEnumerable<T> choices, Func<T, string> label) where T : notnull =>
        AnsiConsole.Prompt(new SelectionPrompt<T>()
            .Title(Esc(title))
            .PageSize(12)
            .UseConverter(label)
            .AddChoices(choices));

    public static string Menu(string title, IEnumerable<string> items) =>
        Select(title, items, Esc);

    public static bool Confirm(string question) =>
        Select(question, new[] { "Да", "Нет" }, s => s) == "Да";

    // Ввод

    public static string AskText(string prompt, int min = 1, int max = 100, string? defaultValue = null)
    {
        var textPrompt = new TextPrompt<string>(Esc(prompt))
            .Validate(s => s.Trim().Length < min ? ValidationResult.Error($"[red]Минимум символов: {min}[/]")
                         : s.Trim().Length > max ? ValidationResult.Error($"[red]Максимум символов: {max}[/]")
                         : ValidationResult.Success());

        if (min == 0) textPrompt.AllowEmpty();
        if (!string.IsNullOrEmpty(defaultValue)) textPrompt.DefaultValue(defaultValue);
        return AnsiConsole.Prompt(textPrompt).Trim();
    }

    public static string AskEmail() =>
        AnsiConsole.Prompt(new TextPrompt<string>("Email:").Validate(s =>
            s.Contains('@') && s.Contains('.') && s.Length <= 200
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Введите корректный email[/]"))).Trim();

    public static string AskPassword(string prompt = "Пароль:", bool checkLength = false) =>
        AnsiConsole.Prompt(new TextPrompt<string>(Esc(prompt)).Secret().Validate(s =>
            !checkLength || s.Length >= 6
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Пароль должен быть не короче 6 символов[/]")));

    public static decimal AskAmount(string prompt, decimal? defaultValue = null)
    {
        var textPrompt = new TextPrompt<string>(Esc(prompt)).Validate(s =>
            TryParseAmount(s, out _)
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Введите положительное число, например 1250,50[/]"));

        if (defaultValue.HasValue)
            textPrompt.DefaultValue(defaultValue.Value.ToString("0.##", Ru));

        TryParseAmount(AnsiConsole.Prompt(textPrompt), out var amount);
        return amount;
    }

    public static DateTime AskDate(string prompt, DateTime defaultValue)
    {
        var textPrompt = new TextPrompt<string>(Esc(prompt))
            .DefaultValue(Date(defaultValue))
            .Validate(s => TryParseDate(s, out _)
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Формат даты: дд.мм.гггг[/]"));

        TryParseDate(AnsiConsole.Prompt(textPrompt), out var date);
        return date;
    }

    /// <summary>Необязательная дата: пустой ввод возвращает null.</summary>
    public static DateTime? AskOptionalDate(string prompt)
    {
        var textPrompt = new TextPrompt<string>(Esc(prompt))
            .AllowEmpty()
            .Validate(s => string.IsNullOrWhiteSpace(s) || TryParseDate(s, out _)
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Формат даты: дд.мм.гггг (или пустая строка)[/]"));

        return TryParseDate(AnsiConsole.Prompt(textPrompt), out var date) ? date : null;
    }

    private static bool TryParseAmount(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var normalized = text.Trim().Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
               && value > 0 && value <= 1_000_000_000_000m;
    }

    private static bool TryParseDate(string? text, out DateTime value) =>
        DateTime.TryParseExact(text?.Trim(), DateFormats, Ru, DateTimeStyles.None, out value);
}
