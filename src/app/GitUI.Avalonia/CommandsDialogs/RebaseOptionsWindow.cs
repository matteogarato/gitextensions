using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace GitUI.CommandsDialogs;

/// <summary>
///     Collects the options for rebasing the current branch.
/// </summary>
public sealed class RebaseOptionsWindow : OptionsWindow
{
    private readonly CheckBox _autoSquash = new() { Content = TranslatedStrings.RebaseAutosquash, IsEnabled = false };
    private readonly CheckBox _autoStash = new() { Content = TranslatedStrings.RebaseAutoStash };

    private readonly CheckBox _committerDate = new()
    {
        Name = "chkCommitterDate", Content = TranslatedStrings.RebaseCommitterDateIsAuthorDate
    };

    private readonly CheckBox _ignoreDate =
        new() { Name = "chkIgnoreDate", Content = TranslatedStrings.RebaseIgnoreDate };

    private readonly CheckBox _interactive =
        new() { Name = "chkInteractive", Content = TranslatedStrings.RebaseInteractive };

    private readonly CheckBox _preserveMerges =
        new() { Name = "chkPreserveMerges", Content = TranslatedStrings.RebasePreserveMerges };

    private readonly CheckBox _specificRange = new() { Content = TranslatedStrings.RebaseSpecificRange };

    private readonly TextBox _upstream =
        new() { PlaceholderText = TranslatedStrings.RebaseRangeUpstreamPrompt, IsEnabled = false };

    private readonly TextBlock _validationError = new()
    {
        Text = TranslatedStrings.RebaseRangeUpstreamRequired, IsVisible = false, TextWrapping = TextWrapping.Wrap
    };

    /// <summary>
    ///     Initializes a new instance of the <see cref="RebaseOptionsWindow" /> class.
    /// </summary>
    /// <param name="branchName">The selected branch to rebase onto.</param>
    /// <param name="autoStash">Whether auto-stash is enabled by default.</param>
    /// <param name="autoSquash">Whether autosquash is enabled by default.</param>
    /// <param name="supportRebaseMerges">Whether Git supports the newer rebase-merges option.</param>
    public RebaseOptionsWindow(string branchName, bool autoStash, bool autoSquash, bool supportRebaseMerges = true)
        : base(TranslatedStrings.RebaseOptionsTitle, 440, 380)
    {
        _autoStash.IsChecked = autoStash;
        _autoSquash.IsChecked = autoSquash;
        _interactive.IsCheckedChanged += (_, _) => UpdateOptionState();
        _preserveMerges.IsCheckedChanged += (_, _) => UpdateOptionState();
        _ignoreDate.IsCheckedChanged += (_, _) => UpdateOptionState();
        _committerDate.IsCheckedChanged += (_, _) => UpdateOptionState();
        _specificRange.Click += (_, _) => _upstream.IsEnabled = _specificRange.IsChecked == true;
        _upstream.TextChanged += (_, _) => _validationError.IsVisible = false;

        Button rebase = new() { Content = TranslatedStrings.RebaseExecute, IsDefault = true };
        rebase.Click += RebaseClick;

        SetOptionsContent(
            rebase,
            [
                new TextBlock
                {
                    Text = string.Format(TranslatedStrings.RebaseOptionsBranchPrompt, branchName),
                    TextWrapping = TextWrapping.Wrap
                },
                _interactive,
                _autoSquash,
                _preserveMerges,
                _ignoreDate,
                _committerDate,
                _specificRange,
                _upstream,
                _validationError,
                _autoStash
            ]);

        return;

        void RebaseClick(object? sender, RoutedEventArgs e)
        {
            if (_specificRange.IsChecked == true && string.IsNullOrWhiteSpace(_upstream.Text))
            {
                _validationError.IsVisible = true;
                return;
            }

            string? upstream = _specificRange.IsChecked == true ? _upstream.Text?.Trim() : null;
            Close(new RebaseConfiguration(
                branchName,
                _autoStash.IsChecked == true,
                _interactive.IsChecked == true,
                _autoSquash.IsChecked == true,
                upstream,
                _preserveMerges.IsChecked == true,
                _ignoreDate.IsChecked == true,
                _committerDate.IsChecked == true,
                supportRebaseMerges));
        }
    }

    private void UpdateOptionState()
    {
        bool interactive = _interactive.IsChecked == true;
        bool preserveMerges = _preserveMerges.IsChecked == true;
        bool ignoreDate = _ignoreDate.IsChecked == true;
        bool committerDate = _committerDate.IsChecked == true;
        _interactive.IsEnabled = !preserveMerges && !ignoreDate && !committerDate;
        _preserveMerges.IsEnabled = !interactive && !ignoreDate && !committerDate;
        _ignoreDate.IsEnabled = !interactive && !preserveMerges && !committerDate;
        _committerDate.IsEnabled = !interactive && !preserveMerges && !ignoreDate;
        _autoSquash.IsEnabled = interactive;
    }
}
