namespace NexusKeeper.ConsoleApp.Screens;

/// <summary>Базовый класс экрана.</summary>
public abstract class Screen
{
    protected AppSession Session { get; }

    protected Screen(AppSession session)
    {
        Session = session;
    }

    public abstract string Title { get; }

    public abstract Task RunAsync();

    protected void Header() => Ui.Title(Title);
}
