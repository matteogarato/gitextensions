using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace GitUI.UserControls.RevisionGrid;

/// <summary>
///     Edits the <see cref="RevisionFilterOptions" />; closes with the new options, or <see langword="null" /> when
///     cancelled.
/// </summary>
public sealed class RevisionFilterWindow : Window
{
    private readonly TextBlock _allBranches = new() { Text = TranslatedStrings.PushScopeAllBranches };

    private readonly TextBox _branchExpressions =
        new() { Name = "txtFilterBranchExpressions", PlaceholderText = TranslatedStrings.FilterBranchExpressionsHint };

    private readonly ListBox _branches = new()
    {
        Name = "lstFilterBranches", SelectionMode = SelectionMode.Multiple, Height = 120
    };

    private readonly CheckBox _currentBranch = new()
    {
        Name = "chkFilterCurrentBranch", Content = TranslatedStrings.FilterCurrentBranchOnly
    };

    private readonly CheckBox _decoration = new()
    {
        Name = "chkFilterDecoration", Content = TranslatedStrings.FilterSimplifyByDecoration
    };

    private readonly CheckBox _firstParent =
        new() { Name = "chkFilterFirstParent", Content = TranslatedStrings.FilterFirstParent };

    private readonly CalendarDatePicker _from = new() { Name = "dtpFilterFrom" };

    private readonly CheckBox _hideMerges =
        new() { Name = "chkFilterHideMerges", Content = TranslatedStrings.FilterHideMerges };

    private readonly CheckBox _ignoreCase =
        new() { Name = "chkFilterIgnoreCase", Content = TranslatedStrings.FilterIgnoreCase };

    private readonly TextBox _limit = new() { Name = "txtFilterCommitLimit", Width = 100 };

    private readonly CheckBox _limitEnabled =
        new() { Name = "chkFilterCommitLimit", Content = TranslatedStrings.FilterCommitLimit };

    private readonly TextBlock _limitError = new()
    {
        Name = "lblFilterCommitLimitError", Text = TranslatedStrings.FilterCommitLimitInvalid, IsVisible = false
    };

    private readonly CheckBox _manualBranches =
        new() { Name = "chkFilterBranchExpressions", Content = TranslatedStrings.FilterBranchExpressions };

    private readonly TextBox _path = new() { Name = "txtFilterPath" };
    private readonly CheckBox _reflog = new() { Name = "chkFilterReflog", Content = TranslatedStrings.FilterReflog };
    private readonly CalendarDatePicker _to = new() { Name = "dtpFilterTo" };

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevisionFilterWindow" /> class.
    /// </summary>
    public RevisionFilterWindow(RevisionFilterOptions current, IReadOnlyList<string> branches)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(branches);

        Title = TranslatedStrings.MoreFiltersTitle;
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _from.SelectedDate = current.DateFrom;
        _to.SelectedDate = current.DateTo;
        _path.Text = current.PathFilter;
        _hideMerges.IsChecked = current.HideMergeCommits;
        _ignoreCase.IsChecked = current.IgnoreCase;
        _limitEnabled.IsChecked = current.CommitsLimit.HasValue;
        _limit.Text = (current.CommitsLimit ?? AppSettings.MaxRevisionGraphCommits).ToString();
        _limit.IsEnabled = _limitEnabled.IsChecked == true;
        _limitEnabled.IsCheckedChanged += (_, _) =>
        {
            _limit.IsEnabled = _limitEnabled.IsChecked == true;
            _limitError.IsVisible = false;
        };
        _firstParent.IsChecked = current.ShowOnlyFirstParent;
        _currentBranch.IsChecked = current.ShowCurrentBranchOnly;
        _reflog.IsChecked = current.ShowReflogReferences;
        _decoration.IsChecked = current.SimplifyByDecoration;
        HashSet<string> selectedBranches = current.BranchFilter
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> availableBranches = branches.ToHashSet(StringComparer.Ordinal);
        bool useExpressions = selectedBranches.Any(branch => !availableBranches.Contains(branch));
        _manualBranches.IsChecked = useExpressions;
        _branchExpressions.Text = useExpressions ? current.BranchFilter : string.Empty;
        foreach (string branch in branches)
        {
            _branches.Items.Add(branch);
            if (selectedBranches.Contains(branch))
            {
                SelectedBranches.Add(branch);
            }
        }

        _branches.SelectionChanged += (_, _) => UpdateBranchState();
        _manualBranches.IsCheckedChanged += (_, _) =>
        {
            if (_manualBranches.IsChecked == true && string.IsNullOrWhiteSpace(_branchExpressions.Text))
            {
                _branchExpressions.Text = string.Join(" ", SelectedBranches.OfType<string>());
            }

            UpdateBranchState();
        };
        _branchExpressions.TextChanged += (_, _) => UpdateBranchState();
        _currentBranch.IsCheckedChanged += (_, _) => UpdateBranchState();
        _reflog.IsCheckedChanged += (_, _) => UpdateBranchState();
        UpdateBranchState();

        Button ok = new() { Content = TranslatedStrings.ApplyFilter, IsDefault = true };
        ok.Click += (_, _) => Apply();
        Button reset = new() { Content = TranslatedStrings.ClearFilter };
        reset.Click += (_, _) => Close(new RevisionFilterOptions());
        Button cancel = new() { Content = TranslatedStrings.Cancel, IsCancel = true };
        cancel.Click += (_, _) => Close(null);

        Content = new StackPanel
        {
            Margin = new Thickness(12),
            Spacing = 8,
            Children =
            {
                Labeled(TranslatedStrings.FilterDateFrom, _from),
                Labeled(TranslatedStrings.FilterDateTo, _to),
                Labeled(TranslatedStrings.FilterPath, _path),
                new TextBlock { Text = TranslatedStrings.Branches },
                _allBranches,
                _branches,
                _manualBranches,
                _branchExpressions,
                _hideMerges,
                _ignoreCase,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 8, Children = { _limitEnabled, _limit }
                },
                _limitError,
                _firstParent,
                _currentBranch,
                _reflog,
                _decoration,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { ok, reset, cancel }
                }
            }
        };
    }

    private IList SelectedBranches
    {
        get => _branches.SelectedItems ?? throw new InvalidOperationException("Branch selection was not created.");
    }

    private static StackPanel Labeled(string label, Control control)
    {
        return new StackPanel { Spacing = 2, Children = { new TextBlock { Text = label }, control } };
    }

    private void Apply()
    {
        int? limit = null;
        if (_limitEnabled.IsChecked == true)
        {
            if (!int.TryParse(_limit.Text, out int value) || value < 0)
            {
                _limitError.IsVisible = true;
                _limit.Focus();
                return;
            }

            limit = value;
        }

        Close(ReadOptions(limit));
    }

    private RevisionFilterOptions ReadOptions(int? commitsLimit)
    {
        return new RevisionFilterOptions
        {
            DateFrom = _from.SelectedDate?.Date,
            DateTo = _to.SelectedDate?.Date,
            PathFilter = _path.Text?.Trim() ?? string.Empty,
            BranchFilter = _manualBranches.IsEnabled
                ? _manualBranches.IsChecked == true
                    ? _branchExpressions.Text?.Trim() ?? string.Empty
                    : string.Join(" ", SelectedBranches.OfType<string>())
                : string.Empty,
            HideMergeCommits = _hideMerges.IsChecked == true,
            IgnoreCase = _ignoreCase.IsChecked == true,
            CommitsLimit = commitsLimit,
            ShowOnlyFirstParent = _firstParent.IsChecked == true,
            ShowCurrentBranchOnly = _currentBranch.IsChecked == true,
            ShowReflogReferences = _reflog.IsChecked == true,
            SimplifyByDecoration = _decoration.IsChecked == true
        };
    }

    private void UpdateBranchState()
    {
        bool branchesEnabled = _currentBranch.IsChecked != true && _reflog.IsChecked != true;
        _manualBranches.IsEnabled = branchesEnabled;
        _branchExpressions.IsEnabled = branchesEnabled && _manualBranches.IsChecked == true;
        _branches.IsEnabled = branchesEnabled && _manualBranches.IsChecked != true;
        _allBranches.IsVisible = branchesEnabled
                                 && (_manualBranches.IsChecked == true
                                     ? string.IsNullOrWhiteSpace(_branchExpressions.Text)
                                     : SelectedBranches.Count == 0);
    }
}
