namespace GitExtensions.Extensibility.Settings;

public abstract class SettingControlBinding<TSetting, TControl>(TSetting setting, TControl? customControl)
    : ISettingControlBinding
    where TControl : Control
    where TSetting : ISetting
{
    protected readonly TSetting Setting = setting;

    private TControl Control
    {
        get
        {
            if (field?.IsDisposed is not false)
            {
                field = CreateControl();
            }

            return field;
        }
    } = customControl;

    public Control GetControl()
    {
        return Control;
    }

    public void LoadSetting(SettingsSource settings)
    {
        LoadSetting(settings, Control);
    }

    /// <summary>
    ///     Saves value from Control to settings
    /// </summary>
    public void SaveSetting(SettingsSource settings)
    {
        SaveSetting(settings, Control);
    }

    public virtual string Caption()
    {
        return Setting.Caption;
    }

    public ISetting GetSetting()
    {
        return Setting;
    }

    /// <summary>
    ///     Creates a control to be placed on FormSettings to edit this setting value
    ///     Control should take care of scalability and resizability of its sub-controls
    /// </summary>
    public abstract TControl CreateControl();

    /// <summary>
    ///     Loads setting value from settings to Control
    /// </summary>
    public abstract void LoadSetting(SettingsSource settings, TControl control);

    /// <summary>
    ///     Saves value from Control to settings
    /// </summary>
    public abstract void SaveSetting(SettingsSource settings, TControl control);
}
