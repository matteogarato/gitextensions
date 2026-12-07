using GitUI.Shells;

namespace GitUI.ConsoleEmulation.ConEmu;

internal sealed class ConEmuConsoleEmulator(IShellProvider shellProvider) : IConsoleEmulator
{
    private const string _darkThemeFallback = "<Tomorrow Night>";
    private const string _lightThemeFallback = "<Tomorrow>";

    private static readonly Font _defaultFont = new("Consolas", 12);

    public string Name
    {
        get => "conemu";
    }

    public string DisplayName
    {
        get => "ConEmu";
    }

    public bool IsSupportedInCurrentEnvironment
    {
        get => OperatingSystem.IsWindows();
    }

    public IReadOnlyCollection<string> AvailableThemes { get; } =
    [
        "<Default Windows scheme>",
        "<Base16>",
        "<Cobalt2>",
        "<ConEmu>",
        "<Gamma 1>",
        "<Monokai>",
        "<Murena scheme>",
        "<PowerShell>",
        "<Solarized>",
        "<Solarized Git>",
        "<Solarized (Luke Maciak)>",
        "<Solarized (John Doe)>",
        "<Solarized Light>",
        "<SolarMe>",
        "<Standard VGA>",
        "<tc-maxx>",
        "<Terminal.app>",
        "<Tomorrow>",
        "<Tomorrow Night>",
        "<Tomorrow Night Blue>",
        "<Tomorrow Night Bright>",
        "<Tomorrow Night Eighties>",
        "<Twilight>",
        "<Ubuntu>",
        "<xterm>",
        "<Zenburn>"
    ];

    public string? DefaultTheme
    {
        get => null;
    }

    public IConsoleCommandRunner CreateCommandRunner(ConsoleEmulatorSettings settings)
    {
        return new ConEmuConsoleCommandRunner(settings with
        {
            Theme = ResolveTheme(settings.Theme), Font = settings.Font ?? _defaultFont
        });
    }

    public IConsoleShellRunner CreateShellRunner(ConsoleEmulatorSettings settings)
    {
        return new ConEmuConsoleShellRunner(shellProvider,
            settings with { Theme = ResolveTheme(settings.Theme), Font = settings.Font ?? _defaultFont });
    }

    internal static string ResolveTheme(string? configuredTheme)
    {
        return string.IsNullOrEmpty(configuredTheme)
            ? Application.IsDarkModeEnabled ? _darkThemeFallback : _lightThemeFallback
            : configuredTheme;
    }
}
