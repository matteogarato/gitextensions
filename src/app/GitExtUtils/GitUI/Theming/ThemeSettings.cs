namespace GitExtUtils.GitUI.Theming;

public class ThemeSettings(
    Theme theme,
    Theme invariantTheme,
    string[] variations,
    bool useSystemVisualStyle)
{
    public static ThemeSettings Default
    {
        get => field ??= new ThemeSettings(Theme.Default, Theme.Default, ThemeVariations.None, true);
    }

    public Theme Theme { get; } = theme;

    public Theme InvariantTheme { get; } = invariantTheme;

    public string[] Variations { get; } = variations;

    public bool UseSystemVisualStyle { get; } = useSystemVisualStyle;
}
