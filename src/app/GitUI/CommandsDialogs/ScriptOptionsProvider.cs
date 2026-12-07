using GitUI.UserControls;

namespace GitUI.CommandsDialogs;

internal sealed class ScriptOptionsProvider(
    Func<IEnumerable<string>> getSelectedRelativePaths,
    Func<int?> getCurrentLineNumber,
    Func<int?> getCurrentColumnNumber)
    : ScriptOptionsProviderBase
{
    private const string _selectedRelativePaths = "SelectedRelativePaths";
    internal const string LineNumber = "LineNumber";
    private const string _columnNumber = "ColumnNumber";

    public ScriptOptionsProvider(FileStatusList fileStatusList, Func<int?> getCurrentLineNumber,
        Func<int?> getCurrentColumn)
        : this(() => fileStatusList.SelectedFolder is { } folder
                ? [folder.Value]
                : fileStatusList.SelectedItems.Select(item => item.Item.Name),
            getCurrentLineNumber, getCurrentColumn)
    {
    }

    private static string[] ImplementedOptions
    {
        get => [_selectedRelativePaths, LineNumber, _columnNumber];
    }

    public override IEnumerable<string> GetValues(string option)
    {
        return option switch
        {
            _selectedRelativePaths => getSelectedRelativePaths().Select(item => item.EscapeForCommandLine()),
            LineNumber => getCurrentLineNumber() is { } lineNumber ? [lineNumber.ToString()] : [],
            _columnNumber => getCurrentColumnNumber() is { } columnNumber ? [columnNumber.ToString()] : [],
            _ => base.GetValues(option)
        };
    }
}
