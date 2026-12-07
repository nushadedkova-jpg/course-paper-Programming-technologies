using NexusKeeper.Core;
using NexusKeeper.Models;

namespace NexusKeeper.ConsoleApp;

/// <summary>Сервисы и текущий пользователь.</summary>
public sealed class AppSession
{
    public ServiceFactory Services { get; }
    public User? User { get; private set; }
    public bool ExitRequested { get; set; }

    public int UserId => User?.Id ?? throw new InvalidOperationException("Пользователь не вошёл в систему");

    public AppSession(ServiceFactory services)
    {
        Services = services;
    }

    public void SignIn(User user) => User = user;
    public void SignOut() => User = null;
}
