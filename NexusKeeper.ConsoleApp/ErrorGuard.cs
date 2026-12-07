using NexusKeeper.Core;
using Serilog;

namespace NexusKeeper.ConsoleApp;

/// <summary>Показывает пользователю понятную ошибку, подробности пишет в журнал.</summary>
public static class ErrorGuard
{
    /// <summary>Возвращает true, если действие выполнено без ошибок.</summary>
    public static async Task<bool> RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (BusinessRuleException ex)
        {
            Ui.Error(ex.Message);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Необработанная ошибка в действии пользователя");
            Ui.Error("Не удалось выполнить действие. Подробности записаны в журнал.");
        }

        return false;
    }
}
