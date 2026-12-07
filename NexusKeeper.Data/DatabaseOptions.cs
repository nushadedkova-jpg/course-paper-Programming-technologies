using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace NexusKeeper.Data;

public static class DatabaseOptions
{
    /// <summary>Настройки подключения к файловой базе SQLite.</summary>
    public static DbContextOptions<AppDbContext> ForSqlite(string databaseFile)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = databaseFile }.ToString();
        return new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;
    }
}
