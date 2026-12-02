using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using GitUI.Compat;

namespace GitUI.CommandsDialogs;

internal sealed class ChangeLogWindow : GitExtensionsFormBase
{
    public ChangeLogWindow()
    {
        Title = TranslatedStrings.ChangeLogTitle;
        Width = 800;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        using Stream stream = typeof(ChangeLogWindow).Assembly.GetManifestResourceStream("GitUI.ChangeLog.md")
                              ?? throw new InvalidOperationException("The embedded change log is missing.");
        using StreamReader reader = new(stream);
        TextBox text = new()
        {
            Name = "txtChangeLog",
            IsReadOnly = true,
            AcceptsReturn = true,
            Text = reader.ReadToEnd()
        };
        ScrollViewer.SetVerticalScrollBarVisibility(text, ScrollBarVisibility.Auto);
        ScrollViewer.SetHorizontalScrollBarVisibility(text, ScrollBarVisibility.Auto);
        Content = text;
    }
}
