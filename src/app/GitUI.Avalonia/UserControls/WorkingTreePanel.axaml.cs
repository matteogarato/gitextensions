using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using GitCommands;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using GitUI.Compat;

namespace GitUI.UserControls;

public partial class WorkingTreePanel : GitExtensionsControl
{
    private bool _canDiscardSelectedLines;
    private bool _canStageSelectedLines;
    private bool _canUnstageSelectedLines;
    private bool _operationInProgress;
    private CommitTemplateItem? _selectedCommitTemplate;
    private string _selectedCommitTemplateText = string.Empty;
    private bool _updatingCommitTemplates;

    public WorkingTreePanel()
    {
        InitializeComponent();

        unstagedTab.Header = TranslatedStrings.UnstagedChanges;
        stagedTab.Header = TranslatedStrings.StagedChanges;
        btnStageSelected.Content = TranslatedStrings.StageSelectedFiles;
        btnStageSelectedLines.Content = TranslatedStrings.StageSelectedLines;
        btnUnstageSelected.Content = TranslatedStrings.UnstageSelectedFiles;
        btnUnstageSelectedLines.Content = TranslatedStrings.UnstageSelectedLines;
        btnDiscardSelectedLines.Content = TranslatedStrings.DiscardSelectedLines;
        btnDiscardStagedSelectedLines.Content = TranslatedStrings.DiscardSelectedLines;
        btnDiscardSelected.Content = TranslatedStrings.DiscardSelectedFiles;
        btnStashSelected.Content = TranslatedStrings.StashSelectedFiles;
        btnIgnoreSelected.Content = TranslatedStrings.AddToGitIgnore;
        chkShowIndexFlaggedFiles.Content = TranslatedStrings.ShowIndexFlaggedFiles;
        chkShowIndexFlaggedFiles.IsCheckedChanged += (_, _) =>
            ShowIndexFlaggedFilesChanged?.Invoke(this, EventArgs.Empty);
        chkShowIgnoredFiles.Content = TranslatedStrings.ShowIgnoredFiles;
        chkShowIgnoredFiles.IsCheckedChanged += (_, _) =>
            ShowIgnoredFilesChanged?.Invoke(this, EventArgs.Empty);
        btnCommit.Content = TranslatedStrings.CommitButton;
        chkAmend.Content = TranslatedStrings.AmendCommitOption;
        chkSignOff.Content = TranslatedStrings.SignOffCommitOption;
        chkNoVerify.Content = TranslatedStrings.NoVerifyCommitOption;
        chkResetAuthor.Content = TranslatedStrings.CommitResetAuthor;
        txtCommitAuthor.PlaceholderText = TranslatedStrings.CommitAuthor;
        txtCommitGpgKeyId.PlaceholderText = TranslatedStrings.CommitGpgKeyId;
        cbxPreviousCommitMessages.PlaceholderText = TranslatedStrings.CommitMessageHistory;
        cbxCommitTemplates.PlaceholderText = TranslatedStrings.CommitTemplates;
        cbxCommitGpgSigning.PlaceholderText = TranslatedStrings.CommitGpgSigning;
        cbxCommitGpgSigning.ItemsSource = new[]
        {
            new CommitSigningOption(TranslatedStrings.CommitGpgDefault, null),
            new CommitSigningOption(TranslatedStrings.CommitGpgDisabled, false),
            new CommitSigningOption(TranslatedStrings.CommitGpgDefaultKey, true),
            new CommitSigningOption(TranslatedStrings.CommitGpgSpecificKey, true, true)
        };
        cbxCommitGpgSigning.ItemTemplate =
            new FuncDataTemplate<CommitSigningOption>((option, _) => new TextBlock { Text = option?.Text });
        cbxCommitTemplates.ItemTemplate =
            new FuncDataTemplate<CommitTemplateItem>((template, _) => new TextBlock { Text = template?.Name });
        cbxPreviousCommitMessages.ItemTemplate = new FuncDataTemplate<CommitMessageHistoryItem>((item, _) =>
            new TextBlock { Text = item?.Preview, TextTrimming = TextTrimming.CharacterEllipsis });
        cbxCommitGpgSigning.SelectedIndex = 0;
        cbxCommitGpgSigning.SelectionChanged += (_, _) => UpdateCommitSigningState();
        cbxCommitTemplates.SelectionChanged += (_, _) => SelectCommitTemplate();
        cbxCommitTemplates.DropDownOpened += (_, _) => CommitTemplatesRequested?.Invoke(this, EventArgs.Empty);
        cbxPreviousCommitMessages.SelectionChanged += (_, _) => SelectCommitMessageHistory();
        chkAmend.IsCheckedChanged += (_, _) =>
        {
            UpdateCommitSigningState();
            AmendChanged?.Invoke(this, chkAmend.IsChecked == true);
        };
        btnCommitAndPush.Content = TranslatedStrings.CommitAndPush;
        ApplyCommitSettings();
        txtCommitMessage.TextChanged += (_, _) =>
        {
            if (!CommitWorkflow.IsAutosquashMessage(CommitMessage))
            {
                IsAutosquashCommitPrepared = false;
            }
        };
        txtCommitMessage.Text = AppSettings.LastCommitMessage;
        txtCommitMessage.PlaceholderText = TranslatedStrings.CommitMessageWatermark;

        lstUnstaged.ItemTemplate = new FuncDataTemplate<GitItemStatus>(CreateFileRow);
        lstStaged.ItemTemplate = new FuncDataTemplate<GitItemStatus>(CreateFileRow);
        lstUnstaged.ContextMenu = CreateIndexFlagsContextMenu(lstUnstaged);
        lstStaged.ContextMenu = CreateIndexFlagsContextMenu(lstStaged);
        lstUnstaged.SelectionChanged += SelectionChangedHandler;
        lstStaged.SelectionChanged += SelectionChangedHandler;
        statusTabs.SelectionChanged += (_, _) => UpdateActionState();
        btnStageSelected.Click += (_, _) => StageSelectedFiles();
        btnStageSelectedLines.Click += (_, _) => StageSelectedLines();
        btnUnstageSelected.Click += (_, _) => UnstageSelectedFiles();
        btnUnstageSelectedLines.Click += (_, _) => UnstageSelectedLines();
        btnDiscardSelectedLines.Click += (_, _) => DiscardSelectedLines();
        btnDiscardStagedSelectedLines.Click += (_, _) => DiscardSelectedLines();
        btnDiscardSelected.Click += (_, _) => DiscardSelectedFiles();
        btnStashSelected.Click += (_, _) => StashSelectedFiles();
        btnIgnoreSelected.Click += (_, _) => IgnoreSelectedFiles();
        btnCommit.Click += (_, _) => CommitRequested?.Invoke(this, GetCommitRequest());
        btnCommitAndPush.Click += (_, _) => CommitRequested?.Invoke(this, GetCommitRequest(true));
        UpdateCommitSigningState();
        UpdateActionState();

        InitializeComplete();
    }

    internal Func<CommitTemplateItem, string?>? CommitTemplateResolver { get; set; }

    internal bool IsAutosquashCommitPrepared { get; private set; }

    /// <summary>
    ///     Gets the number of staged files currently listed.
    /// </summary>
    /// <summary>
    ///     Gets the number of staged and unstaged files currently listed.
    /// </summary>
    public int ChangedCount
    {
        get =>
            StagedCount +
            (lstUnstaged.ItemsSource is IReadOnlyCollection<GitItemStatus> unstaged ? unstaged.Count : 0);
    }

    public int StagedCount
    {
        get => lstStaged.ItemsSource is IReadOnlyCollection<GitItemStatus> staged ? staged.Count : 0;
    }

    /// <summary>
    ///     Gets or sets whether assume-unchanged and skip-worktree files are included in the status lists.
    /// </summary>
    public bool ShowIndexFlaggedFiles
    {
        get => chkShowIndexFlaggedFiles.IsChecked == true;
        set => chkShowIndexFlaggedFiles.IsChecked = value;
    }

    /// <summary>
    ///     Gets or sets whether ignored files are included in the working-tree status lists.
    /// </summary>
    public bool ShowIgnoredFiles
    {
        get => chkShowIgnoredFiles.IsChecked == true;
        set => chkShowIgnoredFiles.IsChecked = value;
    }

    public IReadOnlyList<GitItemStatus> SelectedItems
    {
        get => GetSelectedItems(SelectedList);
    }

    public GitItemStatus? SelectedItem
    {
        get => SelectedItems.FirstOrDefault();
    }

    /// <summary>
    ///     Gets the commit message currently entered.
    /// </summary>
    public string CommitMessage
    {
        get => txtCommitMessage.Text ?? string.Empty;
    }

    private ListBox SelectedList
    {
        get => statusTabs.SelectedItem == stagedTab ? lstStaged : lstUnstaged;
    }

    /// <summary>
    ///     Applies commit preferences without clearing the current message or selections.
    /// </summary>
    public void ApplyCommitSettings()
    {
        btnCommitAndPush.IsVisible = AppSettings.ShowCommitAndPush;
        txtCommitMessage.IsEnabled = AppSettings.UseFormCommitMessage;
        cbxPreviousCommitMessages.IsEnabled = AppSettings.UseFormCommitMessage;
        cbxCommitTemplates.IsEnabled = AppSettings.UseFormCommitMessage;
    }

    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     Occurs when the commit template list is opened.
    /// </summary>
    public event EventHandler? CommitTemplatesRequested;

    public event EventHandler? StageRequested;

    /// <summary>
    ///     Occurs when the user asks to stage selected changed lines.
    /// </summary>
    public event EventHandler? StageSelectedLinesRequested;

    /// <summary>
    ///     Occurs when the user asks to unstage selected changed lines.
    /// </summary>
    public event EventHandler? UnstageSelectedLinesRequested;

    /// <summary>
    ///     Occurs when the user asks to discard selected changed lines.
    /// </summary>
    public event EventHandler? DiscardSelectedLinesRequested;

    public event EventHandler? UnstageRequested;

    public event EventHandler? DiscardRequested;

    /// <summary>
    ///     Occurs when the user asks to stash the selected unstaged files.
    /// </summary>
    public event EventHandler? StashSelectedFilesRequested;

    /// <summary>
    ///     Raised when the selected untracked files should be added to <c>.gitignore</c>.
    /// </summary>
    public event EventHandler? IgnoreSelectedFilesRequested;

    /// <summary>
    ///     Occurs when the visibility of assume-unchanged and skip-worktree files changes.
    /// </summary>
    public event EventHandler? ShowIndexFlaggedFilesChanged;

    /// <summary>
    ///     Occurs when the visibility of ignored files changes.
    /// </summary>
    public event EventHandler? ShowIgnoredFilesChanged;

    /// <summary>
    ///     Occurs when the user changes the assume-unchanged flag for selected tracked files.
    /// </summary>
    public event EventHandler<bool>? AssumeUnchangedRequested;

    /// <summary>
    ///     Occurs when the user changes the skip-worktree flag for selected tracked files.
    /// </summary>
    public event EventHandler<bool>? SkipWorktreeRequested;

    /// <summary>
    ///     Occurs when the user asks to commit the staged changes.
    /// </summary>
    public event EventHandler<CommitRequest>? CommitRequested;

    /// <summary>
    ///     Raised when the amend option is toggled, with the new state.
    /// </summary>
    public event EventHandler<bool>? AmendChanged;

    public void SetStatus(IReadOnlyList<GitItemStatus> status)
    {
        GitItemStatus[] unstaged =
        [
            .. status
                .Where(item => item is { IsStatusOnly: false, Staged: StagedStatus.WorkTree })
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
        ];
        GitItemStatus[] staged =
        [
            .. status
                .Where(item => item is { IsStatusOnly: false, Staged: StagedStatus.Index })
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
        ];

        string[] selectedNames =
        [
            .. GetSelectedItems(lstUnstaged)
                .Concat(GetSelectedItems(lstStaged))
                .Select(item => item.Name)
                .Distinct(StringComparer.Ordinal)
        ];
        lstUnstaged.SelectedItems?.Clear();
        lstStaged.SelectedItems?.Clear();
        lstUnstaged.ItemsSource = unstaged;
        lstStaged.ItemsSource = staged;
        RestoreSelection(lstUnstaged, unstaged, selectedNames);
        RestoreSelection(lstStaged, staged, selectedNames);
        UpdateActionState();
    }

    public void Clear()
    {
        _canStageSelectedLines = false;
        _canUnstageSelectedLines = false;
        _canDiscardSelectedLines = false;
        lstUnstaged.ItemsSource = null;
        lstStaged.ItemsSource = null;
        UpdateActionState();
    }

    public CommitRequest GetCommitRequest()
    {
        return GetCommitRequest(false);
    }

    /// <summary>
    ///     Sets the available previous commit messages.
    /// </summary>
    /// <param name="messages">The messages to display.</param>
    public void SetCommitHistory(IReadOnlyList<CommitMessageHistoryItem> messages)
    {
        cbxPreviousCommitMessages.SelectedItem = null;
        cbxPreviousCommitMessages.ItemsSource = messages;
    }

    /// <summary>
    ///     Sets the available commit templates.
    /// </summary>
    /// <param name="templates">The templates to display.</param>
    /// <param name="preserveSelection">Whether to retain the selected template and message.</param>
    public void SetCommitTemplates(IReadOnlyList<CommitTemplateItem> templates, bool preserveSelection = false)
    {
        CommitTemplateItem? selected = preserveSelection ? cbxCommitTemplates.SelectedItem as CommitTemplateItem : null;
        _updatingCommitTemplates = true;
        try
        {
            cbxCommitTemplates.SelectedItem = null;
            cbxCommitTemplates.ItemsSource = templates;
            if (selected is not null)
            {
                cbxCommitTemplates.SelectedItem = templates.FirstOrDefault(template =>
                    template.Name == selected.Name && template.Text == selected.Text
                                                   && template.IsRegex == selected.IsRegex);
            }
        }
        finally
        {
            _updatingCommitTemplates = false;
        }
    }

    /// <summary>
    ///     Sets the commit message shown in the editor.
    /// </summary>
    /// <param name="message">The message to display.</param>
    public void SetCommitMessage(string message)
    {
        IsAutosquashCommitPrepared = false;
        _selectedCommitTemplate = null;
        txtCommitMessage.Text = message;
    }

    /// <summary>
    ///     Prepares a new autosquash commit without amending the current HEAD.
    /// </summary>
    /// <param name="message">The prepared commit message.</param>
    public void PrepareAutosquashCommit(string message)
    {
        chkAmend.IsChecked = false;
        cbxCommitTemplates.SelectedItem = null;
        cbxPreviousCommitMessages.SelectedItem = null;
        SetCommitMessage(message);
        IsAutosquashCommitPrepared = true;
    }

    /// <summary>
    ///     Moves keyboard focus to the commit message editor.
    /// </summary>
    public void FocusCommitMessage()
    {
        txtCommitMessage.Focus();
    }

    public void ResetCommitOptions()
    {
        IsAutosquashCommitPrepared = false;
        txtCommitMessage.Text = string.Empty;
        chkAmend.IsChecked = false;
        chkNoVerify.IsChecked = false;
        cbxCommitTemplates.SelectedItem = null;
        cbxPreviousCommitMessages.SelectedItem = null;
        _selectedCommitTemplate = null;
    }

    public void SetOperationInProgress(bool isInProgress)
    {
        _operationInProgress = isInProgress;
        btnCommit.IsEnabled = !isInProgress;
        btnCommitAndPush.IsEnabled = !isInProgress;
        UpdateActionState();
    }

    /// <summary>
    ///     Sets whether the selected diff currently has stageable lines.
    /// </summary>
    public void SetCanStageSelectedLines(bool canStage)
    {
        _canStageSelectedLines = canStage;
        UpdateActionState();
    }

    /// <summary>
    ///     Sets whether the selected staged diff currently has unstageable lines.
    /// </summary>
    public void SetCanUnstageSelectedLines(bool canUnstage)
    {
        _canUnstageSelectedLines = canUnstage;
        UpdateActionState();
    }

    /// <summary>
    ///     Sets whether the selected diff currently has lines that can be discarded.
    /// </summary>
    public void SetCanDiscardSelectedLines(bool canDiscard)
    {
        _canDiscardSelectedLines = canDiscard;
        UpdateActionState();
    }

    /// <summary>
    ///     Requests discarding the selected changed lines of the current file diff.
    /// </summary>
    public void DiscardSelectedLines()
    {
        if (btnDiscardSelectedLines.IsEnabled || btnDiscardStagedSelectedLines.IsEnabled)
        {
            DiscardSelectedLinesRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests removing the selected changed lines of the current staged file diff from the index.
    /// </summary>
    public void UnstageSelectedLines()
    {
        if (btnUnstageSelectedLines.IsEnabled)
        {
            UnstageSelectedLinesRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests staging the selected unstaged files.
    /// </summary>
    public void StageSelectedFiles()
    {
        if (btnStageSelected.IsEnabled)
        {
            StageRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests staging the selected changed lines in the current file diff.
    /// </summary>
    public void StageSelectedLines()
    {
        if (btnStageSelectedLines.IsEnabled)
        {
            StageSelectedLinesRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests discarding the selected unstaged files.
    /// </summary>
    public void DiscardSelectedFiles()
    {
        if (btnDiscardSelected.IsEnabled)
        {
            DiscardRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests adding the selected untracked files to <c>.gitignore</c>.
    /// </summary>
    public void IgnoreSelectedFiles()
    {
        if (btnIgnoreSelected.IsEnabled)
        {
            IgnoreSelectedFilesRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests stashing the selected unstaged files.
    /// </summary>
    public void StashSelectedFiles()
    {
        if (btnStashSelected.IsEnabled)
        {
            StashSelectedFilesRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Requests unstaging the selected staged files.
    /// </summary>
    public void UnstageSelectedFiles()
    {
        if (btnUnstageSelected.IsEnabled)
        {
            UnstageRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private static Control CreateFileRow(GitItemStatus? item, INameScope nameScope)
    {
        if (item is null)
        {
            return new TextBlock();
        }

        (string marker, IBrush color) = item switch
        {
            { IsUnmerged: true } => ("U", new SolidColorBrush(Colors.IndianRed)),
            { IsNew: true } => ("A", new SolidColorBrush(Colors.SeaGreen)),
            { IsDeleted: true } => ("D", new SolidColorBrush(Colors.IndianRed)),
            { IsRenamed: true } => ("R", new SolidColorBrush(Colors.SteelBlue)),
            { IsAssumeUnchanged: true } => ("A", new SolidColorBrush(Colors.SlateGray)),
            { IsSkipWorktree: true } => ("S", new SolidColorBrush(Colors.SlateGray)),
            _ => ("M", new SolidColorBrush(Colors.Goldenrod))
        };

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                new TextBlock
                {
                    Text = marker,
                    Foreground = color,
                    FontWeight = FontWeight.Bold,
                    Width = 18,
                    Margin = new Thickness(4, 0, 0, 0)
                },
                new TextBlock
                {
                    Text = item.OldName is null ? item.Name : $"{item.OldName} -> {item.Name}",
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            }
        };
    }

    private ContextMenu CreateIndexFlagsContextMenu(ListBox list)
    {
        MenuItem assumeUnchanged = new()
        {
            Header = TranslatedStrings.AssumeUnchangedMenu, ToggleType = MenuItemToggleType.CheckBox
        };
        MenuItem skipWorktree = new()
        {
            Header = TranslatedStrings.SkipWorktreeMenu, ToggleType = MenuItemToggleType.CheckBox
        };
        assumeUnchanged.Click += (_, _) => AssumeUnchangedRequested?.Invoke(this, assumeUnchanged.IsChecked);
        skipWorktree.Click += (_, _) => SkipWorktreeRequested?.Invoke(this, skipWorktree.IsChecked);

        ContextMenu menu = new() { ItemsSource = new[] { assumeUnchanged, skipWorktree } };
        menu.Opening += (_, _) =>
        {
            IReadOnlyList<GitItemStatus>
                selectedItems = IndexFileFlagsWorkflow.GetEligibleFiles(GetSelectedItems(list));
            bool hasEligibleFiles = selectedItems.Count > 0;
            assumeUnchanged.IsVisible = hasEligibleFiles;
            assumeUnchanged.IsEnabled = hasEligibleFiles && !_operationInProgress;
            assumeUnchanged.IsChecked = selectedItems.Any(item => item.IsAssumeUnchanged);
            skipWorktree.IsVisible = hasEligibleFiles;
            skipWorktree.IsEnabled = hasEligibleFiles && !_operationInProgress;
            skipWorktree.IsChecked = selectedItems.Any(item => item.IsSkipWorktree);
        };
        return menu;
    }

    private CommitRequest GetCommitRequest(bool pushAfterCommit)
    {
        CommitSigningOption? signingOption = cbxCommitGpgSigning.SelectedItem as CommitSigningOption;
        string gpgKeyId = signingOption?.RequiresKey == true ? txtCommitGpgKeyId.Text ?? string.Empty : string.Empty;
        return new CommitRequest(
            txtCommitMessage.Text ?? string.Empty,
            chkAmend.IsChecked == true,
            chkSignOff.IsChecked == true,
            chkNoVerify.IsChecked == true,
            txtCommitAuthor.Text ?? string.Empty,
            signingOption?.Sign,
            gpgKeyId,
            chkAmend.IsChecked == true && chkResetAuthor.IsChecked == true,
            _selectedCommitTemplate is not null,
            _selectedCommitTemplateText,
            pushAfterCommit,
            AppSettings.UseFormCommitMessage);
    }

    private void SelectCommitTemplate()
    {
        if (_updatingCommitTemplates || cbxCommitTemplates.SelectedItem is not CommitTemplateItem template)
        {
            return;
        }

        string? text = template.IsRegex
            ? (CommitTemplateResolver ??
               throw new InvalidOperationException("Commit template resolver is not configured."))(template)
            : template.Text;
        if (text is null)
        {
            _updatingCommitTemplates = true;
            try
            {
                cbxCommitTemplates.SelectedItem = null;
            }
            finally
            {
                _updatingCommitTemplates = false;
            }

            return;
        }

        _selectedCommitTemplate = template;
        _selectedCommitTemplateText = text;
        IsAutosquashCommitPrepared = false;
        txtCommitMessage.Text = text;
        cbxPreviousCommitMessages.SelectedItem = null;
    }

    private void SelectCommitMessageHistory()
    {
        if (cbxPreviousCommitMessages.SelectedItem is not CommitMessageHistoryItem item)
        {
            return;
        }

        _selectedCommitTemplate = null;
        IsAutosquashCommitPrepared = false;
        txtCommitMessage.Text = item.Message;
        cbxCommitTemplates.SelectedItem = null;
    }

    private void UpdateCommitSigningState()
    {
        txtCommitGpgKeyId.IsVisible = cbxCommitGpgSigning.SelectedItem is CommitSigningOption { RequiresKey: true };
        chkResetAuthor.IsEnabled = chkAmend.IsChecked == true;
    }

    private void SelectionChangedHandler(object? sender, SelectionChangedEventArgs e)
    {
        UpdateActionState();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateActionState()
    {
        btnStageSelected.IsEnabled = !_operationInProgress
                                     && statusTabs.SelectedItem != stagedTab
                                     && GetSelectedItems(lstUnstaged).Count > 0;
        btnStageSelectedLines.IsEnabled = btnStageSelected.IsEnabled && _canStageSelectedLines;
        btnDiscardSelected.IsEnabled = btnStageSelected.IsEnabled;
        btnIgnoreSelected.IsEnabled = !_operationInProgress
                                      && statusTabs.SelectedItem != stagedTab
                                      && GetSelectedItems(lstUnstaged)
                                          .Any(item => item is { IsTracked: false, IsNew: true });
        btnStashSelected.IsEnabled = !_operationInProgress
                                     && statusTabs.SelectedItem != stagedTab
                                     && GetSelectedItems(lstUnstaged).Count > 0;
        btnUnstageSelected.IsEnabled = !_operationInProgress
                                       && statusTabs.SelectedItem == stagedTab
                                       && GetSelectedItems(lstStaged).Count > 0;
        btnUnstageSelectedLines.IsEnabled = btnUnstageSelected.IsEnabled && _canUnstageSelectedLines;
        btnDiscardSelectedLines.IsEnabled = btnStageSelected.IsEnabled && _canDiscardSelectedLines;
        btnDiscardStagedSelectedLines.IsEnabled = btnUnstageSelected.IsEnabled && _canDiscardSelectedLines;
    }

    private static IReadOnlyList<GitItemStatus> GetSelectedItems(ListBox list)
    {
        return list.SelectedItems is { } selectedItems
            ? [.. selectedItems.OfType<GitItemStatus>()]
            : [];
    }

    private static void RestoreSelection(ListBox list, IReadOnlyList<GitItemStatus> items,
        IReadOnlyList<string> selectedNames)
    {
        foreach (GitItemStatus item in items.Where(item => selectedNames.Contains(item.Name, StringComparer.Ordinal)))
        {
            list.SelectedItems?.Add(item);
        }
    }

    private sealed record CommitSigningOption(string Text, bool? Sign, bool RequiresKey = false);
}
