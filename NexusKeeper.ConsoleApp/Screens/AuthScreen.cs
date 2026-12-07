using NexusKeeper.Core;

namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>Вход и регистрация.</summary>
public sealed class AuthScreen : Screen
{
    private const string Login = "Войти";
    private const string Register = "Создать аккаунт";
    private const string Exit = "Выход";

    public AuthScreen(AppSession session) : base(session) { }

    public override string Title => "Nexus Keeper — учёт личных финансов";

    public override async Task RunAsync()
    {
        Header();

        switch (Ui.Menu("Добро пожаловать!", new[] { Login, Register, Exit }))
        {
            case Login:
                await ErrorGuard.RunAsync(LoginAsync);
                break;
            case Register:
                await ErrorGuard.RunAsync(RegisterAsync);
                break;
            default:
                Session.ExitRequested = true;
                break;
        }
    }

    private async Task LoginAsync()
    {
        var email = Ui.AskEmail();
        var password = Ui.AskPassword();

        using var scope = Session.Services.Create();
        Session.SignIn(await scope.Auth.LoginAsync(email, password));
    }

    private async Task RegisterAsync()
    {
        var name = Ui.AskText("Имя и фамилия:", 2, 100);
        var email = Ui.AskEmail();
        var password = Ui.AskPassword("Пароль (от 6 символов):", checkLength: true);
        if (password != Ui.AskPassword("Повторите пароль:"))
            throw new BusinessRuleException("Пароли не совпадают.");

        using var scope = Session.Services.Create();
        Session.SignIn(await scope.Auth.RegisterAsync(name, email, password));
        Ui.Success("Аккаунт создан, базовые категории добавлены.");
    }
}
