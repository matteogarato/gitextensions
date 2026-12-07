using System.Diagnostics;
using System.Text.RegularExpressions;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Plugins;
using GitExtensions.Extensibility.Settings;
using GitUI.Properties;

namespace GitUI.Plugin;

internal partial class FailedPluginWrapper : IGitPlugin
{
    private readonly string _exception;
    private readonly string _pluginName = null!;

    public FailedPluginWrapper(Exception loadingException)
    {
        ArgumentNullException.ThrowIfNull(loadingException);

        _exception = loadingException.Demystify().ToString();
        try
        {
            // Try to extract plugin name from exception
            Match match = PluginNameRegex.Match(_exception);
            if (match.Success)
            {
                _pluginName = match.Value;
                Name = $"{TranslatedStrings.FailedToLoadPlugin}: {_pluginName[..Math.Min(50, match.ValueSpan.Length)]}";
            }
        }
        catch (Exception)
        {
            // no-op: best effort
        }
    }

    [GeneratedRegex(@"""GitExtensions.([^""]+)""", RegexOptions.ExplicitCapture)]
    private static partial Regex PluginNameRegex { get; }

    public string? Name { get; } = TranslatedStrings.FailedToLoadPlugin;

    public Guid Id { get; } = Guid.NewGuid();

    public string? Name
    {
        get => Name;
    }

    public string? Description { get; } = TranslatedStrings.FailedToLoadPlugin;
    public Image? Icon { get; } = Resources.bug;
    public IGitPluginSettingsContainer? SettingsContainer { get; set; }
    public bool HasSettings { get; } = false;

    public bool Execute(GitUiEventArgs args)
    {
        DialogResult result = MessageBoxes.Show(
            string.Format(TranslatedStrings.FailedToLoadPluginPopupText, _exception),
            TranslatedStrings.FailedToLoadPlugin, MessageBoxButtons.OKCancel, MessageBoxIcon.Error);
        if (result == DialogResult.OK)
        {
            Clipboard.SetText(_exception);
        }

        return false;
    }

    public IEnumerable<ISetting> GetSettings()
    {
        return [];
    }

    public void Register(IGitUiCommands gitUiCommands)
    {
    }

    public void Unregister(IGitUiCommands gitUiCommands)
    {
    }
}
