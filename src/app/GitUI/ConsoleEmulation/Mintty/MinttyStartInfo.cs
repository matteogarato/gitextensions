using GitCommands.Logging;

namespace GitUI.ConsoleEmulation.Mintty;

internal sealed class MinttyStartInfo
{
    public string ConsoleProcessCommandLine { get; set; } = "";

    public required string StartupDirectory { get; set; }

    public Dictionary<string, string> EnvironmentVariables { get; } = [];

    public Action<int>? ProcessExitedCallback { get; set; }

    public Action? ConsoleClosedCallback { get; set; }

    public required ProcessOperation ProcessOperation { get; set; }

    public Action<string>? AnsiOutputLineCallback { get; set; }
}
