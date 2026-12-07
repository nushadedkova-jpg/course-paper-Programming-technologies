namespace NexusKeeper.Core;

/// <summary>Где приложение хранит данные: база, чеки, журналы. Папку можно переопределить переменной NEXUSKEEPER_HOME.</summary>
public sealed class AppPaths
{
    public string Root { get; }
    public string DatabaseFile { get; }
    public string ReceiptsDirectory { get; }
    public string LogsDirectory { get; }

    public AppPaths(string root)
    {
        Root = root;
        DatabaseFile = Path.Combine(root, "nexuskeeper.db");
        ReceiptsDirectory = Path.Combine(root, "receipts");
        LogsDirectory = Path.Combine(root, "logs");

        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(ReceiptsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    public static AppPaths Resolve()
    {
        var root = Environment.GetEnvironmentVariable("NEXUSKEEPER_HOME");
        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NexusKeeper");
        }
        return new AppPaths(root);
    }
}
