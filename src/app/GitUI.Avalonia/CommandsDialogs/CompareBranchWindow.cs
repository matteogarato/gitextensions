using Avalonia.Controls;
using Avalonia.Data;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

internal sealed class CompareBranchWindow : OptionsWindow
{
    public CompareBranchWindow(IReadOnlyList<IGitRef> branches)
        : base(TranslatedStrings.CompareToBranchMenu, 480, 360)
    {
        ComboBox branch = new()
        {
            Name = "cbxCompareBranch",
            ItemsSource = branches,
            SelectedIndex = 0,
            DisplayMemberBinding = new Binding(nameof(IGitRef.Name))
        };
        Button compare = new()
        {
            Name = "btnCompareBranch",
            Content = TranslatedStrings.Ok,
            IsDefault = true,
            IsEnabled = branch.SelectedItem is IGitRef
        };
        branch.SelectionChanged += (_, _) => compare.IsEnabled = branch.SelectedItem is IGitRef;
        compare.Click += (_, _) =>
        {
            if (branch.SelectedItem is IGitRef selected)
            {
                Close(selected);
            }
        };

        SetOptionsContent(compare, [new TextBlock { Text = TranslatedStrings.Branch }, branch]);
    }
}
