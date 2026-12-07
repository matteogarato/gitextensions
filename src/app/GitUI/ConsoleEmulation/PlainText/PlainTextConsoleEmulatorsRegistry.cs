namespace GitUI.ConsoleEmulation.PlainText;

internal sealed class PlainTextConsoleEmulatorsRegistry : IConsoleEmulatorsRegistry
{
    private PlainTextConsoleEmulatorsRegistry()
    {
    }

    public static PlainTextConsoleEmulatorsRegistry Instance { get; } = new();

    public IReadOnlyCollection<IConsoleEmulator> AvailableConsoleEmulators
    {
        get => [];
    }

    public IConsoleCommandRunner CreateCommandController()
    {
        return new PlainTextConsoleCommandRunner();
    }

    public IConsoleShellRunner? CreateShellRunner()
    {
        return null;
    }
}
