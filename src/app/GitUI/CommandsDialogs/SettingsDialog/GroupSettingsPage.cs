using GitCommands.Settings;
using GitExtensions.Extensibility.Settings;
using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.CommandsDialogs.SettingsDialog;

/// <summary>
///     Page to group other pages.
/// </summary>
public abstract class GroupSettingsPage : Translate, ISettingsPage
{
    protected GroupSettingsPage(string title)
    {
        Title = title;
        Translator.Translate(this, AppSettings.CurrentTranslation);
    }

    public string Title { get; }

    public string GetTitle()
    {
        return Title;
    }

    public Control? GuiControl
    {
        get => null;
    }

    public void OnPageShown()
    {
    }

    public void LoadSettings()
    {
    }

    public void SaveSettings()
    {
    }

    public IEnumerable<string> GetSearchKeywords()
    {
        return [];
    }

    public bool IsInstantSavePage
    {
        get => false;
    }

    public SettingsPageReference PageReference
    {
        get => new SettingsPageReferenceByType(GetType());
    }
}
