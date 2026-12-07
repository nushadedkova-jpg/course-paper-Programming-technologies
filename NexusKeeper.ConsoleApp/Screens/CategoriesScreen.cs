using NexusKeeper.Models;
using Spectre.Console;

namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>Создание, переименование и удаление категорий.</summary>
public sealed class CategoriesScreen : Screen
{
    private const string AddItem = "Добавить";
    private const string EditItem = "Изменить";
    private const string DeleteItem = "Удалить";
    private const string BackItem = "Назад";

    public CategoriesScreen(AppSession session) : base(session) { }

    public override string Title => "Категории";

    public override async Task RunAsync()
    {
        while (true)
        {
            Header();

            var categories = new List<Category>();
            var loaded = await ErrorGuard.RunAsync(async () =>
            {
                using var scope = Session.Services.Create();
                categories.AddRange(await scope.Categories.GetAllAsync(Session.UserId));
                Render(categories, await scope.Categories.GetUsageAsync(Session.UserId));
            });
            if (!loaded) return;

            var choice = Ui.Menu("Что делаем?", new[] { AddItem, EditItem, DeleteItem, BackItem });
            if (choice == BackItem) return;

            await ErrorGuard.RunAsync(() => HandleAsync(choice, categories));
        }
    }

    private static void Render(IEnumerable<Category> categories, Dictionary<int, int> usage)
    {
        var table = Ui.NewTable("Название", "Тип", "Операций");
        table.Columns[2].RightAligned();

        foreach (var c in categories)
        {
            usage.TryGetValue(c.Id, out var count);
            table.AddRow(Ui.Esc(c.Name), Ui.TypeName(c.Type), count.ToString());
        }

        AnsiConsole.Write(table);
    }

    private async Task HandleAsync(string choice, List<Category> categories)
    {
        switch (choice)
        {
            case AddItem:
                await AddAsync();
                break;
            case EditItem:
                await EditAsync(categories);
                break;
            case DeleteItem:
                await DeleteAsync(categories);
                break;
        }
    }

    private async Task AddAsync()
    {
        var name = Ui.AskText("Название:", 1, 50);
        var type = AskType(null);

        using var scope = Session.Services.Create();
        var created = await scope.Categories.CreateAsync(Session.UserId, name, type);
        Ui.Success($"Категория «{created.Name}» создана.");
    }

    private async Task EditAsync(List<Category> categories)
    {
        var category = Pick(categories, "Какую категорию изменить?");
        if (category is null) return;

        var name = Ui.AskText("Новое название:", 1, 50, category.Name);
        var type = AskType(category.Type);

        using var scope = Session.Services.Create();
        await scope.Categories.UpdateAsync(Session.UserId, category.Id, name, type);
        Ui.Success("Категория обновлена.");
    }

    private async Task DeleteAsync(List<Category> categories)
    {
        var category = Pick(categories, "Какую категорию удалить?");
        if (category is null || !Ui.Confirm($"Удалить категорию «{category.Name}»?")) return;

        using var scope = Session.Services.Create();
        await scope.Categories.DeleteAsync(Session.UserId, category.Id);
        Ui.Success("Категория удалена.");
    }

    private static Category? Pick(List<Category> categories, string title)
    {
        if (categories.Count == 0)
        {
            Ui.Warn("Категорий пока нет.");
            return null;
        }

        return Ui.Select(title, categories, Ui.CategoryLabel);
    }

    /// <summary>Выбор типа; текущий тип (если есть) стоит первым.</summary>
    private static TransactionType AskType(TransactionType? current)
    {
        var types = new[] { TransactionType.Income, TransactionType.Expense }
            .OrderByDescending(t => t == current)
            .ToList();

        return Ui.Select("Тип:", types, Ui.TypeName);
    }
}
