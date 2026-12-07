using System.Globalization;
using System.Text;
using NexusKeeper.ConsoleApp;
using NexusKeeper.Core;
using Serilog;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
CultureInfo.DefaultThreadCurrentCulture = Ui.Ru;
CultureInfo.CurrentCulture = Ui.Ru;

var paths = AppPaths.Resolve();
Log.Logger = new LoggerConfiguration()
    .WriteTo.File(Path.Combine(paths.LogsDirectory, "app-.log"), rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var factory = new ServiceFactory(paths);
    await factory.InitializeAsync();
    await new App(factory).RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Критическая ошибка приложения");
    AnsiConsole.MarkupLine($"[red]Критическая ошибка:[/] {Markup.Escape(ex.Message)}");
    AnsiConsole.MarkupLine($"[grey]Подробности в журнале: {Markup.Escape(paths.LogsDirectory)}[/]");
    Console.WriteLine("Нажмите любую клавишу для выхода...");
    Console.ReadKey(true);
}
finally
{
    Log.CloseAndFlush();
}
