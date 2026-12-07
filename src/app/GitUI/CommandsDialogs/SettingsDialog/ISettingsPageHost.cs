using GitExtensions.Extensibility.Settings;

namespace GitUI.CommandsDialogs.SettingsDialog;

public interface ISettingsPageHost
{
    CheckSettingsLogic CheckSettingsLogic { get; }
    void GotoPage(SettingsPageReference settingsPageReference);

    /// <summary>
    ///     needed by ChecklistSettingsPage (TODO: needed here?).
    /// </summary>
    void SaveAll();

    /// <summary>
    ///     needed by ChecklistSettingsPage (TODO: needed here?).
    /// </summary>
    void LoadAll();
}

public class SettingsPageHostMock(CheckSettingsLogic checkSettingsLogic) : ISettingsPageHost
{
    public void GotoPage(SettingsPageReference settingsPageReference)
    {
    }

    public void SaveAll()
    {
    }

    public void LoadAll()
    {
    }

    public CheckSettingsLogic CheckSettingsLogic { get; } = checkSettingsLogic;
}
