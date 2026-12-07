using Avalonia.Controls;
using Avalonia.Data;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

internal sealed class ResetOtherBranchWindow : OptionsWindow
{
    public ResetOtherBranchWindow(IReadOnlyList<IGitRef> branches, ObjectId revision)
        : base(TranslatedStrings.ResetOtherBranchMenu, 480, 360)
    {
        ComboBox branch = new()
        {
            Name = "cbxResetOtherBranch",
            ItemsSource = branches,
            SelectedIndex = 0,
            DisplayMemberBinding = new Binding(nameof(IGitRef.Name))
        };
        Button reset = new()
        {
            Name = "btnResetOtherBranch",
            Content = TranslatedStrings.Ok,
            IsDefault = true,
            IsEnabled = branch.SelectedItem is IGitRef
        };
        branch.SelectionChanged += (_, _) => reset.IsEnabled = branch.SelectedItem is IGitRef;
        reset.Click += (_, _) =>
        {
            if (branch.SelectedItem is IGitRef selected)
            {
                Close(selected);
            }
        };

        SetOptionsContent(
            reset,
            [
                new TextBlock { Text = string.Format(TranslatedStrings.ResetOtherBranchDestination, revision) },
                new TextBlock { Text = TranslatedStrings.Branch },
                branch
            ]);
    }
}
