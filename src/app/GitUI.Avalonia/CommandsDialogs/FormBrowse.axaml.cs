using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using GitCommands;
using GitCommands.Git.Extensions;
using GitCommands.UserRepositoryHistory;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Plugins;
using GitExtensions.Shims.WinForms;
using GitExtUtils.GitUI.Theming;
using GitUI.Compat;
using GitUI.Hotkey;
using GitUI.Plugin;
using GitUI.ScriptsEngine;
using GitUI.UserControls;
using ResourceManager;
using ResourceManager.Hotkey;
using Control = GitExtensions.Shims.WinForms.Control;

namespace GitUI.CommandsDialogs;

// Reduced shell: the read-only browse panels and first repository commands are functional;
// the remaining upstream menus and toolbars arrive with their corresponding dialogs.
public sealed partial class FormBrowse : GitModuleForm, IBrowseRepo
{
    private readonly GridLength _detailsSplitterHeight;
    private readonly CancellationTokenSequence _fileDiffRequestSequence = new();
    private readonly GridLength _leftSplitterWidth;
    private readonly CancellationTokenSequence _recentRepositoriesRequestSequence = new();
    private readonly CancellationTokenSequence _repositoryDataRequestSequence = new();
    private readonly CancellationTokenSequence _revisionFilesRequestSequence = new();
    private readonly CancellationTokenSequence _signatureRequestSequence = new();
    private readonly CancellationTokenSequence _workingTreeDiffRequestSequence = new();
    private readonly CancellationTokenSequence _workingTreeStatusRequestSequence = new();
    private IGitModule? _autosquashTargetModule;
    private IReadOnlyList<HotkeyCommand> _browseHotkeys = [];
    private long _commitTemplateLoadVersion;
    private GridLength _detailsHeight;
    private bool _isClosed;
    private IGitModule? _lastRepositoryModule;
    private GridLength _leftPanelWidth;
    private long _repositoryLoadVersion;
    private long _signatureSelectionVersion;
    private GitItemStatus? _workingTreeDiffItem;
    private bool _workingTreeOperationInProgress;

    public FormBrowse()
    {
        InitializeComponent();
    }

    public FormBrowse(IServiceProvider serviceProvider, GitModule module)
        : this(new GitUiCommands(serviceProvider, module))
    {
    }

    public FormBrowse(IGitUiCommands commands)
        : base(commands, true)
    {
        InitializeComponent();
        UiCommands.BrowseRepo = this;

        RevisionGrid.SelectionChanged += RevisionGrid_SelectionChanged;
        fileStatusList.SelectedIndexChanged += FileStatusList_SelectedIndexChanged;
        fileStatusList.FileHistoryRequested += (_, _) => OpenSelectedFileHistory(false);
        fileStatusList.PathActionRequested +=
            (_, action) => ThreadHelper.FileAndForget(() => HandleFilePathActionAsync(action));
        fileStatusList.BlameRequested += (_, _) => OpenSelectedFileHistory(true);
        workingTreePanel.SelectionChanged += WorkingTreePanel_SelectionChanged;
        workingTreePanel.CommitTemplatesRequested += (_, _) =>
            LoadCommitTemplates(Module, _repositoryLoadVersion, true);
        workingTreePanel.CommitTemplateResolver = ExpandCommitTemplate;
        repoObjectsTree.CopyWorktreePathRequested +=
            (_, path) => ThreadHelper.FileAndForget(() => CopyPathToClipboardAsync(path));
        repoObjectsTree.OpenWorktreeRequested += (_, path) => UiCommands.WorktreeSwitch(this, path);
        repoObjectsTree.DeleteWorktreeRequested += (_, path) => UiCommands.WorktreeDelete(this, path);
        repoObjectsTree.ShowWorktreeInFolderRequested += (_, path) => ShowWorktreeInFolder(path);
        workingTreePanel.ShowIndexFlaggedFilesChanged += (_, _) =>
            LoadWorkingTreeStatus(Module, _repositoryLoadVersion);
        workingTreePanel.ShowIgnoredFilesChanged += (_, _) =>
            LoadWorkingTreeStatus(Module, _repositoryLoadVersion);
        workingTreePanel.StageRequested += (_, _) => ApplyWorkingTreeChanges(true);
        workingTreePanel.AssumeUnchangedRequested +=
            (_, enabled) => SetWorkingTreeFileFlag(WorkingTreeFileFlag.AssumeUnchanged, enabled);
        workingTreePanel.SkipWorktreeRequested +=
            (_, enabled) => SetWorkingTreeFileFlag(WorkingTreeFileFlag.SkipWorktree, enabled);
        workingTreePanel.StageSelectedLinesRequested += (_, _) => StageSelectedLines(false);
        workingTreePanel.UnstageSelectedLinesRequested += (_, _) => StageSelectedLines(true);
        workingTreePanel.DiscardSelectedLinesRequested += (_, _) => DiscardSelectedLines();
        workingTreePanel.UnstageRequested += (_, _) => ApplyWorkingTreeChanges(false);
        workingTreePanel.DiscardRequested += (_, _) => DiscardSelectedChanges();
        fileViewer.SelectionChanged += FileViewer_SelectionChanged;
        _browseHotkeys = UiCommands.GetRequiredService<IHotkeySettingsLoader>()
            .LoadHotkeys(AvaloniaHotkeySettingsManager.BrowseSettingsName);
        AddHandler(KeyDownEvent, BrowseHotkeyKeyDown, RoutingStrategies.Tunnel);
        dashboardMenuItem.Header = ResourceManager.TranslatedStrings.RecentRepositoriesTitle;
        dashboardMenuItem.Click += (_, _) => ToggleDashboard();
        initializeRepositoryMenuItem.Header = TranslatedStrings.InitializeRepository;
        initializeRepositoryMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(InitializeRepositoryAsync);
        cloneRepositoryMenuItem.Header = TranslatedStrings.ForkCloneRepo;
        cloneRepositoryMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(CloneRepositoryAsync);
        gitMaintenanceToolStripMenuItem.Header = TranslatedStrings.GitMaintenanceMenu;
        compressGitDatabaseToolStripMenuItem.Header = TranslatedStrings.CompressGitDatabaseMenu;
        compressGitDatabaseToolStripMenuItem.Click += (_, _) => CompressGitDatabase();
        verifyRepositoryMenuItem.Header = TranslatedStrings.VerifyRepositoryMenu;
        verifyRepositoryMenuItem.Click += (_, _) => UiCommands.StartVerifyDatabaseDialog(this);
        deleteIndexLockToolStripMenuItem.Header = TranslatedStrings.DeleteIndexLockMenu;
        deleteIndexLockToolStripMenuItem.Click += (_, _) => DeleteIndexLock();
        cleanupRepositoryMenuItem.Header = TranslatedStrings.CleanupRepositoryMenu;
        cleanupRepositoryMenuItem.Click += (_, _) => UiCommands.StartCleanupRepositoryDialog(this);
        reflogMenuItem.Header = TranslatedStrings.ShowReflogMenu;
        reflogMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowReflogAsync);
        lblDashboardTitle.Text = ResourceManager.TranslatedStrings.RecentRepositoriesTitle;
        btnDashboardOpen.Content = ResourceManager.TranslatedStrings.OpenSelectedRepository;
        btnDashboardOpenFolder.Content = TranslatedStrings.Open;
        btnDashboardRemove.Content = ResourceManager.TranslatedStrings.RemoveFromRecentList;
        btnDashboardClear.Content = ResourceManager.TranslatedStrings.ClearRecentRepositories;
        btnDashboardReturn.Content = ResourceManager.TranslatedStrings.ReturnToRepository;
        lstRecentRepositories.ItemTemplate = new FuncDataTemplate<Repository>((repository, _) =>
            new TextBlock { Text = repository.Path, TextTrimming = TextTrimming.CharacterEllipsis });
        lstRecentRepositories.SelectionChanged += (_, _) => UpdateRecentRepositoryActionState();
        lstRecentRepositories.DoubleTapped += (_, _) => OpenSelectedRecentRepository();
        btnDashboardOpen.Click += (_, _) => OpenSelectedRecentRepository();
        btnDashboardOpenFolder.Click += OpenToolStripMenuItemClick;
        btnDashboardRemove.Click += (_, _) => RemoveSelectedRecentRepository();
        btnDashboardClear.Click += (_, _) => ClearRecentRepositories();
        btnDashboardReturn.Click += (_, _) => SetDashboardVisible(
            false,
            Module.IsValidGitWorkingDir());
        resetAllMenuItem.Header = TranslatedStrings.ResetAllChangesMenu;
        resetAllMenuItem.Click += (_, _) => ResetAllChanges();
        goToCommitMenuItem.Header = TranslatedStrings.GoToCommitMenu;
        goToCommitMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(GoToCommitAsync);
        goToSuperprojectMenuItem.Header = TranslatedStrings.GoToSuperprojectMenu;
        goToSuperprojectMenuItem.Click += (_, _) => GoToSuperproject();
        commitMenuItem.Header = TranslatedStrings.CommitMenu;
        commitMenuItem.Click += (_, _) => ShowCommitPanel();
        addFilesMenuItem.Header = TranslatedStrings.AddFilesTitle + "...";
        addFilesMenuItem.Click += (_, _) => UiCommands.StartAddFilesDialog(this);
        bisectMenuItem.Header = TranslatedStrings.BisectMenu;
        bisectStartMenuItem.Header = TranslatedStrings.BisectStartMenu;
        bisectGoodMenuItem.Header = TranslatedStrings.BisectGoodCurrentMenu;
        bisectBadMenuItem.Header = TranslatedStrings.BisectBadCurrentMenu;
        bisectSkipMenuItem.Header = TranslatedStrings.BisectSkipCurrentMenu;
        bisectStopMenuItem.Header = TranslatedStrings.BisectStopMenu;
        bisectMenuItem.SubmenuOpened += (_, _) =>
        {
            bool inProgress = Module.InTheMiddleOfBisect();
            bisectStartMenuItem.IsEnabled = !inProgress;
            bisectGoodMenuItem.IsEnabled = inProgress;
            bisectBadMenuItem.IsEnabled = inProgress;
            bisectSkipMenuItem.IsEnabled = inProgress;
            bisectStopMenuItem.IsEnabled = inProgress;
        };
        bisectStartMenuItem.Click += (_, _) => RunBisectCommand(Commands.BeginBisect());
        bisectGoodMenuItem.Click += (_, _) =>
            RunBisectCommand(Commands.MarkBisect(GitBisectOption.Good));
        bisectBadMenuItem.Click += (_, _) =>
            RunBisectCommand(Commands.MarkBisect(GitBisectOption.Bad));
        bisectSkipMenuItem.Click += (_, _) =>
            RunBisectCommand(Commands.MarkBisect(GitBisectOption.Skip));
        bisectStopMenuItem.Click += (_, _) => RunBisectCommand(Commands.EndBisect());
        undoLastCommitMenuItem.Header = TranslatedStrings.UndoLastCommitMenu;
        undoLastCommitMenuItem.Click += (_, _) => UndoLastCommit();
        workingTreePanel.CommitRequested += (_, request) => CommitStagedChanges(request);
        workingTreePanel.AmendChanged += (_, isAmend) => LoadAmendMessage(isAmend);
        workingTreePanel.StashSelectedFilesRequested += (_, _) =>
        {
            string[] selectedFiles = [.. workingTreePanel.SelectedItems.Select(item => item.Name)];
            ThreadHelper.FileAndForget(() => StashChangesAsync(selectedFiles));
        };
        workingTreePanel.IgnoreSelectedFilesRequested += (_, _) => IgnoreSelectedFiles();
        fileListTabs.SelectionChanged += FileListTabs_SelectionChanged;
        fileViewer.SetDiffOptionsEnabled(fileListTabs.SelectedItem == commitFilesTab);
        fileViewer.DiffOptionsChanged += FileViewer_DiffOptionsChanged;
        signatureTab.Header = TranslatedStrings.SignatureTab;
        revisionFileTree.SelectedFileChanged += (_, _) => ShowRevisionTreeFile();
        revisionFileTree.FileActivated += (_, _) => OpenRevisionTreeFileHistory(false);
        revisionFileTree.BlameRequested += (_, _) => OpenRevisionTreeFileHistory(true);
        revisionFileTree.CopyPathRequested +=
            (_, path) => ThreadHelper.FileAndForget(() => CopyPathToClipboardAsync(path));
        revisionFileTree.CopyFullPathRequested += (_, path) =>
        {
            string fullPath = FilePathWorkflow.GetFullPath(Module.WorkingDir, path);
            ThreadHelper.FileAndForget(() => CopyPathToClipboardAsync(fullPath));
        };
        repoObjectsTree.SelectionChanged += RepoObjectsTree_SelectionChanged;
        InitializeBranchContextMenu();
        stashChangesMenuItem.Header = TranslatedStrings.StashChangesMenu;
        stashChangesMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(() => StashChangesAsync());
        stashStagedMenuItem.Header = TranslatedStrings.StashStagedMenu;
        stashStagedMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(StashStagedAsync);
        stashManagerMenuItem.Header = TranslatedStrings.StashManagerMenu;
        stashManagerMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowStashManagerAsync);
        stashOptionsMenuItem.Header = TranslatedStrings.StashOptionsMenu;
        stashOptionsMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ConfigureStashOptionsAsync);
        pullMergeMenuItem.Header = TranslatedStrings.PullMergeMenu;
        pullRebaseMenuItem.Header = TranslatedStrings.PullRebaseMenu;
        pushMenuItem.Header = TranslatedStrings.PushMenu;
        forcePushMenuItem.Header = TranslatedStrings.ForcePushMenu;
        pullMergeMenuItem.Click += (_, _) => PullCurrentBranch(false);
        pullRebaseMenuItem.Click += (_, _) => PullCurrentBranch(true);
        pushMenuItem.Click += (_, _) => PushCurrentBranch(ForcePushOptions.DoNotForce);
        forcePushMenuItem.Click += (_, _) => PushCurrentBranch(ForcePushOptions.ForceWithLease);
        pullOptionsMenuItem.Header = TranslatedStrings.PullOptionsTitle + "...";
        pushOptionsMenuItem.Header = TranslatedStrings.PushOptionsTitle + "...";
        pullOptionsMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(PullWithOptionsAsync);
        pushOptionsMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(PushWithOptionsAsync);
        formatPatchMenuItem.Header = TranslatedStrings.FormatPatchMenu;
        formatPatchMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(FormatPatchAsync);
        applyPatchMenuItem.Header = TranslatedStrings.ApplyPatchMenu;
        applyPatchMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ApplyPatchAsync);
        viewPatchMenuItem.Header = TranslatedStrings.ViewPatchMenu;
        viewPatchMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ViewPatchAsync);
        openToolStripMenuItem.Click += OpenToolStripMenuItemClick;
        refreshToolStripMenuItem.Click += RefreshToolStripMenuItemClick;
        remoteManagementMenuItem.Header = TranslatedStrings.RemoteManagementMenu;
        remoteManagementMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ManageRemotesAsync);
        submoduleManagementMenuItem.Header = TranslatedStrings.Submodules;
        submoduleManagementMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ManageSubmodulesAsync);
        pluginsMenuItem.Header = TranslatedStrings.PluginsMenu;
        pluginsMenuItem.PointerEntered += (_, _) => RefreshRepositoryPluginMenu();
        fetchAllToolStripMenuItem.Click += fetchAllToolStripMenuItem_Click;
        viewToolStripMenuItem.Header = AvaloniaTranslationUtils.ToAvaloniaMnemonics(TranslatedStrings.View);
        _leftPanelWidth = repositoryWorkspace.ColumnDefinitions[0].Width;
        _leftSplitterWidth = repositoryWorkspace.ColumnDefinitions[1].Width;
        _detailsHeight = revisionWorkspace.RowDefinitions[2].Height;
        _detailsSplitterHeight = revisionWorkspace.RowDefinitions[1].Height;
        showLeftPanelMenuItem.Header = TranslatedStrings.ShowLeftPanel;
        showSplitViewMenuItem.Header = TranslatedStrings.ShowSplitView;
        showLeftPanelMenuItem.Click += (_, _) => SetLeftPanelVisible(showLeftPanelMenuItem.IsChecked);
        showSplitViewMenuItem.Click += (_, _) => SetSplitViewVisible(showSplitViewMenuItem.IsChecked);
        SetLeftPanelVisible(true);
        SetSplitViewVisible(AppSettings.ShowSplitViewLayout);
        lightThemeMenuItem.Header = TranslatedStrings.LightTheme;
        darkThemeMenuItem.Header = TranslatedStrings.DarkTheme;
        systemThemeMenuItem.Header = TranslatedStrings.SystemTheme;
        commandLogMenuItem.Header = TranslatedStrings.CommandLogTitle;
        commandLogMenuItem.Click += (_, _) => CommandLogWindow.ShowOrActivate(this);
        keyboardShortcutsMenuItem.Header = ResourceManager.TranslatedStrings.KeyboardShortcutsMenu;
        keyboardShortcutsMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ConfigureHotkeysAsync);
        diffToolWorkingTreeMenuItem.Header = TranslatedStrings.DiffToolWorkingTreeMenu;
        diffToolWorkingTreeMenuItem.Click += (_, _) => OpenDiffTool(GitRevision.IndexGuid, GitRevision.WorkTreeGuid);
        settingsMenuItem.Header = TranslatedStrings.SettingsMenu;
        settingsMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowSettingsAsync);
        sparseCheckoutMenuItem.Header = TranslatedStrings.SparseTitle;
        sparseCheckoutMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowSparseCheckoutAsync);
        helpMenuItem.Header = AvaloniaTranslationUtils.ToAvaloniaMnemonics(TranslatedStrings.HelpMenu);
        userManualMenuItem.Header = AvaloniaTranslationUtils.ToAvaloniaMnemonics(TranslatedStrings.UserManualMenu);
        userManualMenuItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => OpenUserManualAsync(Launcher, new Uri(AppSettings.DocumentationBaseUrl)));
        changeLogMenuItem.Header = TranslatedStrings.ChangeLogTitle;
        changeLogMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowChangeLogAsync);
        donateMenuItem.Header = TranslatedStrings.DonateTitle;
        donateMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(() => OpenDonationPageAsync(Launcher));
        aboutMenuItem.Header = TranslatedStrings.AboutTitle;
        aboutMenuItem.Click += (_, _) => ThreadHelper.FileAndForget(ShowAboutAsync);
        userScriptsMenuItem.Header = ResourceManager.TranslatedStrings.ScriptsMenu;
        ReloadUserScriptsMenu();
        lightThemeMenuItem.Click += (_, _) => SetTheme(ThemeId.DefaultLight);
        darkThemeMenuItem.Click += (_, _) => SetTheme(ThemeId.DefaultDark);
        systemThemeMenuItem.Click += (_, _) => SetTheme(ThemeId.WindowsAppColorModeId);
        btnContinueRebase.Content = TranslatedStrings.ContinueRebase;
        btnEditRebaseTodo.Content = TranslatedStrings.EditRebaseTodo;
        btnContinueMerge.Content = TranslatedStrings.ButtonContinue;
        btnContinuePatch.Content = TranslatedStrings.ButtonContinue;
        btnResolveConflicts.Content = TranslatedStrings.ResolveMergeConflicts;
        btnSkipRebase.Content = TranslatedStrings.SkipRebase;
        btnAbortRebase.Content = TranslatedStrings.AbortRebase;
        btnAbortMerge.Content = TranslatedStrings.AbortMerge;
        btnAbortPatch.Content = TranslatedStrings.AbortPatch;
        btnContinueCommitPick.Content = TranslatedStrings.ButtonContinue;
        btnAbortCommitPick.Content = TranslatedStrings.AbortOperation;
        btnContinueRebase.Click += (_, _) =>
            RunOperationRecoveryCommand(RepositoryOperation.Rebase, Commands.ContinueRebase(), true);
        btnEditRebaseTodo.Click += (_, _) =>
            RunOperationRecoveryCommand(RepositoryOperation.Rebase, RebaseWorkflow.BuildEditTodo());
        btnContinueMerge.Click += (_, _) =>
            RunOperationRecoveryCommand(RepositoryOperation.Merge, Commands.ContinueMerge(), true);
        btnContinuePatch.Click += (_, _) =>
            RunOperationRecoveryCommand(RepositoryOperation.Patch, Commands.Resolved(), true);
        btnResolveConflicts.Click += (_, _) => ResolveConflicts();
        btnSkipRebase.Click += (_, _) => RunOperationRecoveryCommand(RepositoryOperation.Rebase, Commands.SkipRebase());
        btnAbortRebase.Click +=
            (_, _) => RunOperationRecoveryCommand(RepositoryOperation.Rebase, Commands.AbortRebase());
        btnAbortMerge.Click += (_, _) => RunOperationRecoveryCommand(RepositoryOperation.Merge, Commands.AbortMerge());
        btnAbortPatch.Click += (_, _) => RunOperationRecoveryCommand(RepositoryOperation.Patch, Commands.Abort());
        btnContinueCommitPick.Click += (_, _) => ContinueCommitPick();
        btnAbortCommitPick.Click += (_, _) => AbortCommitPick();
        UiCommands.PostRepositoryChanged += UICommands_PostRepositoryChanged;
        Closed += FormBrowse_Closed;

        ReloadRepository();

        InitializeComplete();
    }

    public GitRevision? GetLatestSelectedRevision()
    {
        return RevisionGrid.SelectedRevision;
    }

    public IReadOnlyList<GitRevision> GetSelectedRevisions()
    {
        return RevisionGrid.SelectedRevisions;
    }

    public Point GetQuickItemSelectorLocation()
    {
        return new Point(0, 0);
    }

    public void GoToRef(string refName, bool showNoRevisionMsg, bool toggleSelection = false)
    {
        if (RevisionGrid.GoToRef(refName))
        {
            return;
        }

        if (showNoRevisionMsg)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoResultsFound);
        }
    }

    public void SetWorkingDir(string? path, ObjectId selectedId = default, ObjectId firstId = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            UiCommands.PostRepositoryChanged -= UICommands_PostRepositoryChanged;
            if (PluginRegistry.IsInitialized)
            {
                PluginRegistry.Unregister(UiCommands, this);
            }

            UiCommands = UiCommands.WithWorkingDirectory(null);
            UiCommands.BrowseRepo = this;
            UiCommands.PostRepositoryChanged += UICommands_PostRepositoryChanged;
            if (PluginRegistry.IsInitialized)
            {
                PluginRegistry.Register(UiCommands, this);
            }

            ReloadRepository();
            return;
        }

        ObjectId revisionToSelect = selectedId.IsZero ? firstId : selectedId;
        if (OpenRepository(path) && !revisionToSelect.IsZero)
        {
            RevisionGrid.SelectRevision(revisionToSelect);
        }
    }

    private void ResetSelectedFile(GitItemStatus file, bool toFirstParent)
    {
        if (_workingTreeOperationInProgress
            || RevisionGrid.SelectedRevision is not { } revision
            || !(toFirstParent
                ? ResetWorkflow.CanResetFileToParent(revision, file)
                : ResetWorkflow.CanResetFileToRevision(revision, file)))
        {
            return;
        }

        string destination = toFirstParent
            ? TranslatedStrings.ResetFileToFirstParentMenu
            : TranslatedStrings.ResetFileToSelectedRevisionMenu;
        string confirmation =
            $"{destination}?{Environment.NewLine}{string.Format(TranslatedStrings.ConfirmDiscardChanges, 1)}";
        if (MessageBoxes.Show(this, confirmation, TranslatedStrings.ResetChangesCaption, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes
            || !ReferenceEquals(RevisionGrid.SelectedRevision, revision)
            || !ReferenceEquals(fileStatusList.SelectedItem, file))
        {
            return;
        }

        RunWorkingTreeReset(module =>
        {
            FullPathResolver resolver = new(() => module.WorkingDir);
            bool succeeded;
            string output;
            if (toFirstParent)
            {
                succeeded = ResetWorkflow.ResetFileToParent(module, revision, file, resolver, out output);
            }
            else
            {
                succeeded = ResetWorkflow.ResetFileToRevision(module, revision, file, resolver, out output);
            }

            return succeeded ? string.Empty : string.IsNullOrEmpty(output) ? TranslatedStrings.Error : output;
        });
    }

    private void ReloadUserScriptsMenu()
    {
        userScriptsMenuItem.Items.Clear();

        List<ScriptInfo> scripts =
        [
            .. UiCommands.GetRequiredService<IScriptsManager>()
                .GetScripts()
                .Where(script => script is { Enabled: true, OnEvent: ScriptEvent.ShowInUserMenuBar })
        ];

        foreach (ScriptInfo script in scripts)
        {
            MenuItem menuItem = new()
            {
                Header = string.IsNullOrWhiteSpace(script.Name)
                    ? TranslatedStrings.ScriptText
                    : script.GetDisplayName(),
                IsEnabled = !string.IsNullOrWhiteSpace(script.Command)
            };
            menuItem.Click += (_, _) => ExecuteUserScript(script);
            userScriptsMenuItem.Items.Add(menuItem);
        }

        userScriptsMenuItem.IsEnabled = scripts.Count > 0;
    }

    private void ExecuteUserScript(ScriptInfo script)
    {
        if (IsPluginCommand(script.Command))
        {
            PluginRegistry.InitializeAll(this);
            PluginRegistry.Register(UiCommands, this);
        }

        UiCommands.GetRequiredService<IScriptsRunner>()
            .RunScript(script, this, UiCommands, ScriptOptionsProviderBase.Default);
    }

    private static bool IsPluginCommand(string? command)
    {
        return command is not null
               && (command.StartsWith("plugin:", StringComparison.OrdinalIgnoreCase)
                   || command.StartsWith("{plugin", StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshRepositoryPluginMenu()
    {
        pluginsMenuItem.Items.Clear();
        if (!Module.IsValidGitWorkingDir())
        {
            return;
        }

        try
        {
            PluginRegistry.InitializeRepositoryCommandPlugins(this);
            foreach (IRepositoryCommandPlugin plugin in PluginRegistry.RepositoryCommandPlugins)
            {
                MenuItem pluginMenuItem = new() { Header = plugin.Name };
                foreach (IRepositoryPluginCommand command in plugin.Commands)
                {
                    bool canExecute;
                    try
                    {
                        canExecute = command.CanExecute(Module);
                    }
                    catch (Exception exception)
                    {
                        MessageBoxes.ShowError(this, exception.ToStringWithData());
                        continue;
                    }

                    MenuItem commandMenuItem = new() { Header = command.Name, IsEnabled = canExecute };
                    commandMenuItem.Click += (_, _) =>
                        ThreadHelper.FileAndForget(() => ExecuteRepositoryPluginCommandAsync(command));
                    pluginMenuItem.Items.Add(commandMenuItem);
                }

                if (pluginMenuItem.Items.Count > 0)
                {
                    pluginsMenuItem.Items.Add(pluginMenuItem);
                }
            }
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private void CompressGitDatabase()
    {
        UiCommands.StartCommandLineProcessDialog(this, Commands.GarbageCollect());
    }

    private void DeleteIndexLock()
    {
        try
        {
            Module.UnlockIndex(true);
        }
        catch (FileDeleteException exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private async Task ExecuteRepositoryPluginCommandAsync(IRepositoryPluginCommand command)
    {
        try
        {
            await RepositoryPluginCommandRunner.ExecuteAsync(UiCommands, command);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private void ReloadRepository()
    {
        if (_isClosed)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = Interlocked.Increment(ref _repositoryLoadVersion);
        CancellationToken dataRequestCancellationToken = _repositoryDataRequestSequence.Next();
        _workingTreeStatusRequestSequence.Next();
        _revisionFilesRequestSequence.Next();
        _signatureRequestSequence.Next();
        _signatureSelectionVersion++;
        _fileDiffRequestSequence.Next();
        _workingTreeDiffRequestSequence.Next();
        _recentRepositoriesRequestSequence.Next();
        SetOperationStatus(default);

        bool repositoryChanged = !ReferenceEquals(_lastRepositoryModule, module);
        if (repositoryChanged)
        {
            _lastRepositoryModule = module;
            _workingTreeOperationInProgress = false;
            workingTreePanel.SetOperationInProgress(false);
        }

        bool isValidWorkingDir = module.IsValidGitWorkingDir();
        IAppTitleGenerator appTitleGenerator = UiCommands.GetRequiredService<IAppTitleGenerator>();
        Title = appTitleGenerator.Generate(module.WorkingDir, isValidWorkingDir, string.Empty);

        refreshToolStripMenuItem.IsEnabled = isValidWorkingDir;
        fetchAllToolStripMenuItem.IsEnabled = false;
        gitMaintenanceToolStripMenuItem.IsEnabled = isValidWorkingDir;
        verifyRepositoryMenuItem.IsEnabled = isValidWorkingDir;
        cleanupRepositoryMenuItem.IsEnabled = isValidWorkingDir;
        reflogMenuItem.IsEnabled = isValidWorkingDir;
        bisectMenuItem.IsEnabled = isValidWorkingDir;
        applyPatchMenuItem.IsEnabled = isValidWorkingDir;
        viewPatchMenuItem.IsEnabled = isValidWorkingDir;
        remoteManagementMenuItem.IsEnabled = isValidWorkingDir;
        submoduleManagementMenuItem.IsEnabled = isValidWorkingDir;
        openToolStripMenuItem.IsEnabled = true;
        UpdateThemeMenu();
        fileStatusList.Clear();
        fileStatusList.CanOpenWithDifftool = false;
        fileStatusList.CanResetFileToSelectedRevision = false;
        fileStatusList.CanResetFileToFirstParent = false;
        fileViewer.ViewPatch(string.Empty);
        _workingTreeDiffItem = null;
        workingTreePanel.SetCanStageSelectedLines(false);
        CommitInfo.Revision = null;
        lblSignatureStatus.Text = string.Empty;
        txtSignatureDetails.Text = string.Empty;
        if (fileListTabs.SelectedItem == signatureTab)
        {
            fileListTabs.SelectedItem = commitFilesTab;
        }

        signatureTab.IsVisible = false;

        if (isValidWorkingDir)
        {
            SetDashboardVisible(false, isValidWorkingDir);
            lblRepoPath.Text = module.WorkingDir;
            lblStatus.Text = TranslatedStrings.LoadingData;
            LoadCommitOptions(module, loadVersion, repositoryChanged);
            RevisionGrid.ReloadRevisions(module);
            repoObjectsTree.SetRefs([]);
            commitFilesTab.Header = TranslatedStrings.CommitFiles;
            revisionTreeTab.Header = TranslatedStrings.FileTree;
            workingTreeTab.Header = TranslatedStrings.WorkingTree;
            ThreadHelper.FileAndForget(async () =>
            {
                try
                {
                    string branchName = module.GetSelectedBranch();
                    IReadOnlyList<IGitRef> refs = module.GetRefs(RefsFilter.NoFilter);
                    IReadOnlyList<GitStash> stashes = module.GetStashes(true);
                    IReadOnlyList<GitWorktree> worktrees = module.GetWorktrees();

                    if (dataRequestCancellationToken.IsCancellationRequested)
                    {
                        return;
                    }

                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(dataRequestCancellationToken);
                    if (!IsCurrentRepositoryLoad(module, loadVersion))
                    {
                        return;
                    }

                    foreach (IGitRef gitRef in refs.Where(gitRef => gitRef.IsHead))
                    {
                        gitRef.IsSelected = gitRef.Name == branchName;
                    }

                    lblRepoPath.Text = branchName.Length > 0
                        ? $"{module.WorkingDir}  —  {branchName}"
                        : module.WorkingDir;
                    Title = appTitleGenerator.Generate(module.WorkingDir, isValidWorkingDir, branchName);
                    repoObjectsTree.SetRefs(refs, stashes, worktrees, module.WorkingDir);
                    LoadWorkingTreeStatus(module, loadVersion);
                }
                catch (OperationCanceledException) when (dataRequestCancellationToken.IsCancellationRequested)
                {
                }
                catch (Exception exception)
                {
                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                    if (IsCurrentRepositoryLoad(module, loadVersion))
                    {
                        lblStatus.Text = exception.ToStringWithData();
                    }
                }
            });
        }
        else
        {
            SetDashboardVisible(true, isValidWorkingDir);
            lblRepoPath.Text = module.WorkingDir ?? string.Empty;
            lblStatus.Text = string.IsNullOrWhiteSpace(module.WorkingDir)
                ? string.Empty
                : TranslatedStrings.DirectoryInvalidRepository;
            workingTreePanel.Clear();
            repoObjectsTree.SetRefs([]);
            LoadRecentRepositories();
        }
    }

    internal bool OpenRepository(string path)
    {
        if (_isClosed)
        {
            return false;
        }

        string? workingDir = GitModule.TryFindGitWorkingDir(path);
        if (workingDir is null)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.DirectoryInvalidRepository);
            return false;
        }

        UiCommands.PostRepositoryChanged -= UICommands_PostRepositoryChanged;
        if (PluginRegistry.IsInitialized)
        {
            PluginRegistry.Unregister(UiCommands, this);
        }

        UiCommands = UiCommands.WithWorkingDirectory(workingDir);
        UiCommands.BrowseRepo = this;
        UiCommands.PostRepositoryChanged += UICommands_PostRepositoryChanged;
        if (PluginRegistry.IsInitialized)
        {
            PluginRegistry.Register(UiCommands, this);
        }

        ReloadRepository();
        RecordRecentRepository(workingDir);
        return true;
    }

    private void ToggleDashboard()
    {
        bool isValidWorkingDir = Module.IsValidGitWorkingDir();
        SetDashboardVisible(!dashboardPanel.IsVisible || !isValidWorkingDir, isValidWorkingDir);
    }

    private void BrowseHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        if (!AvaloniaHotkeyKeyConverter.TryCreateKeyData(e.Key, e.KeyModifiers, out Keys keyData))
        {
            return;
        }

        HotkeyCommand? hotkey = _browseHotkeys.FirstOrDefault(command => command.KeyData == keyData);
        if (hotkey is null || keyData == Keys.None || !ExecuteBrowseHotkey(hotkey.CommandCode))
        {
            return;
        }

        e.Handled = true;
    }

    private bool ExecuteBrowseHotkey(int commandCode)
    {
        switch ((AvaloniaBrowseHotkeyCommand)commandCode)
        {
            case AvaloniaBrowseHotkeyCommand.OpenRepository:
                openToolStripMenuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                return true;
            case AvaloniaBrowseHotkeyCommand.ToggleDashboard:
                ToggleDashboard();
                return true;
            case AvaloniaBrowseHotkeyCommand.Refresh:
                refreshToolStripMenuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                return true;
            case AvaloniaBrowseHotkeyCommand.Pull:
                PullCurrentBranch(false);
                return true;
            case AvaloniaBrowseHotkeyCommand.Push:
                PushCurrentBranch(ForcePushOptions.DoNotForce);
                return true;
            default:
                return false;
        }
    }

    private async Task ShowSettingsAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        SettingsWindow dialog = new(Module);
        if (await dialog.ShowDialog<bool>(this))
        {
            workingTreePanel.ApplyCommitSettings();
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task ShowAboutAsync()
    {
        AboutWindow dialog = new(Module);
        await dialog.ShowDialog<bool>(this);
    }

    private async Task ShowChangeLogAsync()
    {
        ChangeLogWindow dialog = new();
        await dialog.ShowDialog<bool>(this);
    }

    internal Task OpenUserManualAsync(ILauncher launcher, Uri uri)
    {
        return OpenExternalLinkAsync(launcher, uri, TranslatedStrings.UserManualOpenFailed);
    }

    internal Task OpenDonationPageAsync(ILauncher launcher)
    {
        return OpenExternalLinkAsync(launcher, new Uri("https://opencollective.com/gitextensions"),
            TranslatedStrings.DonateOpenFailed);
    }

    private async Task OpenExternalLinkAsync(ILauncher launcher, Uri uri, string errorFormat)
    {
        bool launched;
        try
        {
            launched = await launcher.LaunchUriAsync(uri);
        }
        catch (Exception exception) when (exception is IOException or Win32Exception or InvalidOperationException
                                              or NotSupportedException)
        {
            MessageBoxes.ShowError(this, string.Format(errorFormat, uri)
                                         + Environment.NewLine + exception.Message);
            return;
        }

        if (!launched)
        {
            MessageBoxes.ShowError(this, string.Format(errorFormat, uri));
        }
    }

    private async Task ConfigureHotkeysAsync()
    {
        AvaloniaHotkeySettingsManager settingsManager = UiCommands.GetRequiredService<AvaloniaHotkeySettingsManager>();
        HotkeySettingsWindow dialog = new(settingsManager);
        bool saved = await dialog.ShowDialog<bool>(this);
        if (saved)
        {
            _browseHotkeys = settingsManager.LoadHotkeys(AvaloniaHotkeySettingsManager.BrowseSettingsName);
        }
    }

    private void SetDashboardVisible(bool isVisible, bool isValidWorkingDir)
    {
        bool showDashboard = isVisible || !isValidWorkingDir;
        dashboardPanel.IsVisible = showDashboard;
        repositoryWorkspace.IsVisible = !showDashboard;
        repositoryInfoPanel.IsVisible = !showDashboard;
        btnDashboardReturn.IsVisible = showDashboard && isValidWorkingDir;
        goToCommitMenuItem.IsEnabled = isValidWorkingDir;
        goToSuperprojectMenuItem.IsEnabled = isValidWorkingDir && Module.SuperprojectModule is not null;
        commitMenuItem.IsEnabled = isValidWorkingDir && !Module.IsBareRepository();
        addFilesMenuItem.IsEnabled = isValidWorkingDir && !Module.IsBareRepository();
        sparseCheckoutMenuItem.IsEnabled = isValidWorkingDir && !Module.IsBareRepository();
        undoLastCommitMenuItem.IsEnabled = isValidWorkingDir && !Module.IsBareRepository();

        if (showDashboard)
        {
            LoadRecentRepositories();
        }
    }

    private void UndoLastCommit()
    {
        if (!AppSettings.DontConfirmUndoLastCommit.Value
            && MessageBoxes.Show(
                this,
                TranslatedStrings.UndoLastCommitConfirmation,
                TranslatedStrings.UndoLastCommitCaption,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        if (UiCommands.StartGitCommandProcessDialog(this, ResetWorkflow.BuildUndoLastCommit())
            && IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private void LoadRecentRepositories()
    {
        CancellationToken cancellationToken = _recentRepositoriesRequestSequence.Next();
        ThreadHelper.FileAndForget(async () =>
        {
            IList<Repository> repositories;
            try
            {
                repositories = await RepositoryHistoryManager.Locals.LoadRecentHistoryAsync();
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!cancellationToken.IsCancellationRequested && !_isClosed)
                {
                    lblDashboardStatus.Text = exception.ToStringWithData();
                }

                return;
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!cancellationToken.IsCancellationRequested && !_isClosed && dashboardPanel.IsVisible)
            {
                lstRecentRepositories.ItemsSource = repositories.ToArray();
                lblDashboardStatus.Text = repositories.Count == 0 ? TranslatedStrings.NoResultsFound : string.Empty;
                UpdateRecentRepositoryActionState();
            }
        });
    }

    private void UpdateRecentRepositoryActionState()
    {
        bool hasSelection = lstRecentRepositories.SelectedItem is Repository;
        btnDashboardOpen.IsEnabled = hasSelection;
        btnDashboardRemove.IsEnabled = hasSelection;
        btnDashboardClear.IsEnabled = lstRecentRepositories.Items.Count > 0;
    }

    private void OpenSelectedRecentRepository()
    {
        if (lstRecentRepositories.SelectedItem is Repository repository)
        {
            OpenRepository(repository.Path);
        }
    }

    private void RemoveSelectedRecentRepository()
    {
        if (lstRecentRepositories.SelectedItem is not Repository repository)
        {
            return;
        }

        UpdateRecentRepositories(async () =>
        {
            await RepositoryHistoryManager.Locals.RemoveRecentAsync(repository.Path);
        });
    }

    private void ClearRecentRepositories()
    {
        UpdateRecentRepositories(async () =>
        {
            await RepositoryHistoryManager.Locals.SaveRecentHistoryAsync([]);
        });
    }

    private void RecordRecentRepository(string path)
    {
        AppSettings.RecentWorkingDir = path;
        try
        {
            ThreadHelper.JoinableTaskFactory.Run(() => RepositoryHistoryManager.Locals.AddAsMostRecentAsync(path));
            if (dashboardPanel.IsVisible)
            {
                LoadRecentRepositories();
            }
        }
        catch (Exception exception)
        {
            lblDashboardStatus.Text = exception.ToStringWithData();
        }
    }

    private void UpdateRecentRepositories(Func<Task> update)
    {
        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                await update();
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!_isClosed)
                {
                    lblDashboardStatus.Text = exception.ToStringWithData();
                }

                return;
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!_isClosed && dashboardPanel.IsVisible)
            {
                LoadRecentRepositories();
            }
        });
    }

    private bool IsCurrentRepositoryLoad(IGitModule module, long loadVersion)
    {
        return loadVersion == _repositoryLoadVersion && ReferenceEquals(Module, module);
    }

    private void LoadWorkingTreeStatus(IGitModule module, long loadVersion)
    {
        if (_isClosed)
        {
            return;
        }

        CancellationToken cancellationToken = _workingTreeStatusRequestSequence.Next();
        bool showIndexFlaggedFiles = workingTreePanel.ShowIndexFlaggedFiles;
        bool showIgnoredFiles = workingTreePanel.ShowIgnoredFiles;
        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                IReadOnlyList<GitItemStatus> status = module.GetAllChangedFilesWithSubmodulesStatus(!showIgnoredFiles,
                    !showIndexFlaggedFiles,
                    !showIndexFlaggedFiles,
                    UntrackedFilesMode.Default,
                    cancellationToken);
                RepositoryOperationState operationState = GetRepositoryOperationState(module);
                string statusText = FormatWorkingTreeStatus(status);

                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
                if (!IsCurrentRepositoryLoad(module, loadVersion))
                {
                    return;
                }

                workingTreePanel.SetStatus(status);
                SetOperationStatus(operationState);
                fetchAllToolStripMenuItem.IsEnabled = !operationState.IsActive;
                lblStatus.Text = statusText;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (IsCurrentRepositoryLoad(module, loadVersion))
                {
                    SetOperationStatus(default);
                    lblStatus.Text = exception.ToStringWithData();
                }
            }
        });
    }

    private static RepositoryOperationState GetRepositoryOperationState(IGitModule module)
    {
        // A stopped rebase may also leave MERGE_HEAD, so classify it before merge.
        bool isRebaseInProgress = module.InTheMiddleOfRebase();
        bool isMergeInProgress = module.InTheMiddleOfMerge();
        bool isPatchInProgress = module.InTheMiddleOfPatch();
        bool isBisectInProgress = module.InTheMiddleOfBisect();
        bool isCherryPickInProgress = File.Exists(module.ResolveGitInternalPath("CHERRY_PICK_HEAD"));
        bool isRevertInProgress = File.Exists(module.ResolveGitInternalPath("REVERT_HEAD"));
        bool hasUnresolvedConflicts = module.InTheMiddleOfConflictedMerge();
        RepositoryOperation operation = isRebaseInProgress ? RepositoryOperation.Rebase
            : isMergeInProgress ? RepositoryOperation.Merge
            : isPatchInProgress ? RepositoryOperation.Patch
            : isCherryPickInProgress ? RepositoryOperation.CherryPick
            : isRevertInProgress ? RepositoryOperation.Revert
            : isBisectInProgress ? RepositoryOperation.Bisect
            : hasUnresolvedConflicts ? RepositoryOperation.Unknown
            : RepositoryOperation.None;

        return new RepositoryOperationState(operation, hasUnresolvedConflicts);
    }

    private void SetOperationStatus(RepositoryOperationState state)
    {
        operationStatusPanel.IsVisible = state.IsActive;
        btnResolveConflicts.IsVisible = state.HasUnresolvedConflicts;
        btnContinueRebase.IsVisible = state is { Operation: RepositoryOperation.Rebase, HasUnresolvedConflicts: false };
        btnEditRebaseTodo.IsVisible = state.Operation == RepositoryOperation.Rebase;
        btnContinueMerge.IsVisible = state is { Operation: RepositoryOperation.Merge, HasUnresolvedConflicts: false };
        btnContinuePatch.IsVisible = state is { Operation: RepositoryOperation.Patch, HasUnresolvedConflicts: false };
        btnContinueCommitPick.IsVisible =
            state.Operation is RepositoryOperation.CherryPick or RepositoryOperation.Revert
            && !state.HasUnresolvedConflicts;
        btnSkipRebase.IsVisible = state.Operation == RepositoryOperation.Rebase;
        btnAbortRebase.IsVisible = state.Operation == RepositoryOperation.Rebase;
        btnAbortMerge.IsVisible = state.Operation == RepositoryOperation.Merge;
        btnAbortPatch.IsVisible = state.Operation == RepositoryOperation.Patch;
        btnAbortCommitPick.IsVisible = state.Operation is RepositoryOperation.CherryPick or RepositoryOperation.Revert;

        string operationText = state.Operation switch
        {
            RepositoryOperation.Rebase => TranslatedStrings.RebaseInProgress,
            RepositoryOperation.Merge => TranslatedStrings.MergeInProgress,
            RepositoryOperation.Patch => TranslatedStrings.PatchInProgress,
            RepositoryOperation.CherryPick => TranslatedStrings.CherryPickInProgress,
            RepositoryOperation.Revert => TranslatedStrings.RevertInProgress,
            RepositoryOperation.Bisect => TranslatedStrings.BisectInProgress,
            RepositoryOperation.Unknown when state.HasUnresolvedConflicts => TranslatedStrings
                .UnrecognizedConflictOperation,
            RepositoryOperation.Unknown => TranslatedStrings.UnrecognizedOperationInProgress,
            _ => string.Empty
        };

        lblOperationStatus.Text = AppendConflictStatus(operationText);

        return;

        string AppendConflictStatus(string text)
        {
            return state.HasUnresolvedConflicts
                ? $"{text}{Environment.NewLine}{TranslatedStrings.UnresolvedConflicts}"
                : text;
        }
    }

    private void ResolveConflicts()
    {
        if (UiCommands.StartResolveConflictsDialog(this))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private void ContinueCommitPick()
    {
        RunCommitPickRecoveryCommand(true);
    }

    private void AbortCommitPick()
    {
        RunCommitPickRecoveryCommand(false);
    }

    private void RunCommitPickRecoveryCommand(bool continueOperation)
    {
        IGitModule module = Module;
        RepositoryOperationState state;
        try
        {
            state = GetRepositoryOperationState(module);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
            return;
        }

        ArgumentString? command = (state.Operation, continueOperation) switch
        {
            (RepositoryOperation.CherryPick, true) when !state.HasUnresolvedConflicts => Commands.ContinueCherryPick(),
            (RepositoryOperation.Revert, true) when !state.HasUnresolvedConflicts => Commands.ContinueRevert(),
            (RepositoryOperation.CherryPick, false) => Commands.AbortCherryPick(),
            (RepositoryOperation.Revert, false) => Commands.AbortRevert(),
            _ => null
        };
        if (command is not { } arguments)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.RecoveryActionStateChanged);
            UiCommands.RepoChangedNotifier.Notify();
            return;
        }

        RunOperationRecoveryCommand(state.Operation, arguments, continueOperation);
    }

    private void RunOperationRecoveryCommand(RepositoryOperation expectedOperation, ArgumentString arguments,
        bool requireResolvedConflicts = false)
    {
        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        RepositoryOperationState currentState;
        try
        {
            currentState = GetRepositoryOperationState(module);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
            return;
        }

        if (!IsCurrentRepositoryLoad(module, loadVersion)
            || currentState.Operation != expectedOperation
            || (requireResolvedConflicts && currentState.HasUnresolvedConflicts))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.RecoveryActionStateChanged);
            UiCommands.RepoChangedNotifier.Notify();
            return;
        }

        UiCommands.StartGitCommandProcessDialog(this, arguments);

        if (IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task PullWithOptionsAsync()
    {
        IGitModule module = Module;
        IReadOnlyList<string> remotes = module.GetRemoteNames();
        if (remotes.Count == 0)
        {
            MessageBoxes.ShowError(this, RemoteWorkflow.Validate(module, false) ?? TranslatedStrings.RemoteLabel);
            return;
        }

        PullOptionsWindow dialog = new(remotes, RemoteWorkflow.ResolveRemote(module), false);
        PullOptions? options = await dialog.ShowDialog<PullOptions?>(this);
        if (options is null)
        {
            return;
        }

        bool fetchOnly = options.Mode == PullMode.FetchOnly;
        RunRemoteCommand(
            RemoteWorkflow.BuildPull(module, options),
            fetchOnly ? ScriptEvent.BeforeFetch : ScriptEvent.BeforePull,
            fetchOnly ? ScriptEvent.AfterFetch : ScriptEvent.AfterPull);
        if (options.Mode != PullMode.FetchOnly)
        {
            HandOffConflicts(module, options.Mode == PullMode.Rebase);
        }
    }

    private async Task PushWithOptionsAsync()
    {
        IGitModule module = Module;
        IReadOnlyList<string> remotes = module.GetRemoteNames();
        if (remotes.Count == 0)
        {
            MessageBoxes.ShowError(this, RemoteWorkflow.Validate(module, false) ?? TranslatedStrings.RemoteLabel);
            return;
        }

        PushOptionsWindow dialog = new(remotes, RemoteWorkflow.ResolveRemote(module), module.GetSelectedBranch(true),
            false);
        PushOptions? options = await dialog.ShowDialog<PushOptions?>(this);
        if (options is null)
        {
            return;
        }

        if (options.Scope == PushScope.CurrentBranch && string.IsNullOrEmpty(module.GetSelectedBranch(true)))
        {
            MessageBoxes.ShowError(this, RemoteWorkflow.Validate(module, true) ?? TranslatedStrings.PushOptionsTitle);
            return;
        }

        if (options.Force != ForcePushOptions.DoNotForce
            && !ConfirmForcePush(module, options.Remote))
        {
            return;
        }

        RunRemoteCommand(RemoteWorkflow.BuildPush(module, options), ScriptEvent.BeforePush, ScriptEvent.AfterPush);
    }

    private void HandOffConflicts(IGitModule module, bool rebase)
    {
        bool conflicted = rebase
            ? module.InTheMiddleOfRebase() && module.InTheMiddleOfConflictedMerge()
            : module.InTheMiddleOfConflictedMerge();
        if (conflicted)
        {
            UiCommands.StartResolveConflictsDialog(this);
        }
    }

    private void PullCurrentBranch(bool rebase)
    {
        IGitModule module = Module;
        if (!TryResolveRemote(module, false, out string remote))
        {
            return;
        }

        RunRemoteCommand(RemoteWorkflow.BuildPull(module, remote, rebase), ScriptEvent.BeforePull,
            ScriptEvent.AfterPull);
    }

    private void PushCurrentBranch(ForcePushOptions force)
    {
        IGitModule module = Module;
        if (!TryResolveRemote(module, true, out string remote))
        {
            return;
        }

        if (force != ForcePushOptions.DoNotForce
            && !ConfirmForcePush(module, remote))
        {
            return;
        }

        RunRemoteCommand(RemoteWorkflow.BuildPush(module, remote, force), ScriptEvent.BeforePush,
            ScriptEvent.AfterPush);
    }

    private bool ConfirmForcePush(IGitModule module, string remote)
    {
        return MessageBoxes.Show(
            this,
            string.Format(TranslatedStrings.ConfirmForcePush, module.GetSelectedBranch(true), remote),
            TranslatedStrings.ForcePushMenu,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private bool TryResolveRemote(IGitModule module, bool requiresBranch, out string remote)
    {
        remote = RemoteWorkflow.ResolveRemote(module) ?? string.Empty;
        string? error = RemoteWorkflow.Validate(module, requiresBranch);
        if (error is not null)
        {
            lblStatus.Text = error;
            MessageBoxes.ShowError(this, error);
            return false;
        }

        return true;
    }

    private bool RunRemoteCommand(ArgumentString arguments, ScriptEvent beforeEvent = ScriptEvent.None,
        ScriptEvent afterEvent = ScriptEvent.None)
    {
        return RunWithLifecycleScripts(beforeEvent, afterEvent,
            () => UiCommands.StartGitCommandProcessDialog(this, arguments));
    }

    // After scripts run only on success, matching the WinForms behaviour; a failing before script cancels the command.
    private bool RunWithLifecycleScripts(ScriptEvent beforeEvent, ScriptEvent afterEvent, Func<bool> run)
    {
        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        IScriptsRunner? scriptsRunner = beforeEvent == ScriptEvent.None && afterEvent == ScriptEvent.None
            ? null
            : UiCommands.GetRequiredService<IScriptsRunner>();
        if (beforeEvent != ScriptEvent.None && scriptsRunner?.RunEventScripts(beforeEvent, this) == false)
        {
            return false;
        }

        bool succeeded = run();
        if (IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }

        if (succeeded && afterEvent != ScriptEvent.None)
        {
            scriptsRunner?.RunEventScripts(afterEvent, this);
        }

        return succeeded;
    }

    private void InitializeBranchContextMenu()
    {
        MenuItem checkoutItem = new() { Header = TranslatedStrings.CheckoutBranchMenu };
        MenuItem checkoutWithMergeItem = new() { Header = TranslatedStrings.CheckoutBranchMergeChangesMenu };
        MenuItem checkoutWithStashItem = new() { Header = TranslatedStrings.CheckoutBranchStashChangesMenu };
        MenuItem checkoutWithResetItem = new() { Header = TranslatedStrings.CheckoutBranchDiscardChangesMenu };
        MenuItem createItem = new() { Header = TranslatedStrings.CreateBranchMenu };
        MenuItem createWithoutCheckoutItem = new() { Header = TranslatedStrings.CreateBranchWithoutCheckoutMenu };
        MenuItem createOrphanItem = new() { Header = TranslatedStrings.CreateOrphanBranchMenu };
        MenuItem renameItem = new() { Header = TranslatedStrings.RenameBranchMenu };
        MenuItem deleteItem = new() { Header = TranslatedStrings.DeleteBranchMenu };
        MenuItem deleteRemoteBranchItem = new() { Header = TranslatedStrings.DeleteRemoteBranchMenu };
        MenuItem forceDeleteItem = new() { Header = TranslatedStrings.ForceDeleteBranchMenu };
        MenuItem mergeItem = new() { Header = TranslatedStrings.MergeBranchMenu };
        MenuItem rebaseItem = new() { Header = TranslatedStrings.RebaseOntoMenu };
        MenuItem createTagItem = new() { Header = TranslatedStrings.CreateTagMenu };
        MenuItem deleteTagItem = new() { Header = TranslatedStrings.DeleteTagMenu };
        MenuItem stashApplyItem = new() { Header = TranslatedStrings.StashApplyMenu };
        MenuItem stashPopItem = new() { Header = TranslatedStrings.StashPopMenu };
        MenuItem stashDropItem = new() { Header = TranslatedStrings.StashDropMenu };
        stashApplyItem.Click += (_, _) => RunSelectedStash(StashWorkflow.BuildApply);
        stashPopItem.Click += (_, _) => RunSelectedStash(stash => StashWorkflow.BuildPop(stash));
        stashDropItem.Click += (_, _) => DropSelectedStash();
        checkoutItem.Click += (_, _) => CheckoutSelectedRef();
        checkoutWithMergeItem.Click += (_, _) => CheckoutSelectedRef(LocalChangesAction.Merge);
        checkoutWithStashItem.Click += (_, _) => CheckoutSelectedRefWithStash();
        checkoutWithResetItem.Click += (_, _) => CheckoutSelectedRefWithReset();
        createItem.Click += (_, _) => ThreadHelper.FileAndForget(() => CreateBranchAtSelectionAsync(true));
        createWithoutCheckoutItem.Click +=
            (_, _) => ThreadHelper.FileAndForget(() => CreateBranchAtSelectionAsync(false));
        createOrphanItem.Click += (_, _) => ThreadHelper.FileAndForget(CreateOrphanBranchAtSelectionAsync);
        renameItem.Click += (_, _) => ThreadHelper.FileAndForget(RenameSelectedBranchAsync);
        deleteItem.Click += (_, _) => DeleteSelectedBranch();
        deleteRemoteBranchItem.Click += (_, _) => DeleteSelectedRemoteBranch();
        forceDeleteItem.Click += (_, _) => ForceDeleteSelectedBranch();
        mergeItem.Click += (_, _) => ThreadHelper.FileAndForget(MergeSelectedBranchAsync);
        rebaseItem.Click += (_, _) => ThreadHelper.FileAndForget(RebaseSelectedBranchAsync);
        createTagItem.Click += (_, _) => ThreadHelper.FileAndForget(CreateTagAtSelectedRefAsync);
        deleteTagItem.Click += (_, _) => DeleteSelectedTag();

        ContextMenu menu = new()
        {
            ItemsSource = new[]
            {
                checkoutItem, checkoutWithMergeItem, checkoutWithStashItem, checkoutWithResetItem, createItem,
                createWithoutCheckoutItem, createOrphanItem, renameItem, deleteItem, deleteRemoteBranchItem,
                forceDeleteItem, mergeItem, rebaseItem, createTagItem, deleteTagItem, stashApplyItem,
                stashPopItem, stashDropItem
            }
        };
        AvaloniaTranslationUtils.NormalizeMenuMnemonics(menu);
        menu.Opening += (_, _) =>
        {
            IGitRef? selectedRef = repoObjectsTree.SelectedRef;
            checkoutItem.IsEnabled = BranchWorkflow.CanCheckout(selectedRef);
            checkoutWithMergeItem.IsEnabled = checkoutItem.IsEnabled;
            checkoutWithStashItem.IsEnabled = checkoutItem.IsEnabled;
            checkoutWithResetItem.IsEnabled = checkoutItem.IsEnabled;
            renameItem.IsEnabled = BranchWorkflow.CanRename(selectedRef);
            deleteItem.IsEnabled = BranchWorkflow.CanDelete(selectedRef);
            deleteRemoteBranchItem.IsEnabled = BranchWorkflow.CanDeleteRemoteBranch(selectedRef);
            forceDeleteItem.IsEnabled = BranchWorkflow.CanForceDelete(selectedRef);
            mergeItem.IsEnabled = MergeWorkflow.CanMerge(selectedRef, Module.GetSelectedBranch(true));
            rebaseItem.IsEnabled = RebaseWorkflow.Validate(Module, selectedRef?.Name) is null &&
                                   selectedRef is { IsTag: false };
            createTagItem.IsEnabled = selectedRef is not null && TagWorkflow.CanCreateTag(selectedRef.ObjectId);
            deleteTagItem.IsEnabled = TagWorkflow.CanDeleteTag(selectedRef);
            bool stashSelected = repoObjectsTree.SelectedStash is not null;
            stashApplyItem.IsEnabled = stashSelected;
            stashPopItem.IsEnabled = stashSelected;
            stashDropItem.IsEnabled = stashSelected;
            createItem.IsEnabled = selectedRef is not null || RevisionGrid.SelectedRevision is not null;
            createWithoutCheckoutItem.IsEnabled = createItem.IsEnabled;
            createOrphanItem.IsEnabled = createItem.IsEnabled;
        };
        repoObjectsTree.ContextMenu = menu;
        InitializeRevisionContextMenu();
    }

    private async Task MergeSelectedBranchAsync()
    {
        IGitRef? source = repoObjectsTree.SelectedRef;
        if (source is null || !MergeWorkflow.CanMerge(source, Module.GetSelectedBranch(true)))
        {
            return;
        }

        MergeOptionsWindow dialog = new(source.Name);
        MergeOptions? options = await dialog.ShowDialog<MergeOptions?>(this);
        if (options is not { } mergeOptions)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        string? messageFile = MergeWorkflow.WriteMessageFile(mergeOptions.Message);
        try
        {
            RunWithLifecycleScripts(
                ScriptEvent.BeforeMerge,
                ScriptEvent.AfterMerge,
                () => UiCommands.StartGitCommandProcessDialog(this,
                    MergeWorkflow.BuildMerge(module, source, mergeOptions, messageFile)));
        }
        finally
        {
            if (messageFile is not null)
            {
                File.Delete(messageFile);
            }
        }

        if (!IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        UiCommands.RepoChangedNotifier.Notify();
        if (module.InTheMiddleOfConflictedMerge())
        {
            UiCommands.StartResolveConflictsDialog(this);
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task RebaseSelectedBranchAsync()
    {
        IGitRef? source = repoObjectsTree.SelectedRef;
        IGitModule module = Module;
        string? validationError = RebaseWorkflow.Validate(module, source?.Name);
        if (source is null || source.IsTag || validationError is not null)
        {
            if (validationError is not null)
            {
                MessageBoxes.ShowError(this, validationError);
            }

            return;
        }

        RebaseOptionsWindow dialog = new(source.Name, AppSettings.RebaseAutoStash,
            module.GetEffectiveSetting<bool>("rebase.autosquash") is true, module.GitVersion.SupportRebaseMerges);
        RebaseConfiguration? configuration = await dialog.ShowDialog<RebaseConfiguration?>(this);
        if (configuration is null)
        {
            return;
        }

        validationError = RebaseWorkflow.Validate(module, configuration.Onto);
        if (validationError is not null)
        {
            MessageBoxes.ShowError(this, validationError);
            return;
        }

        AppSettings.RebaseAutoStash = configuration.AutoStash;
        long loadVersion = _repositoryLoadVersion;
        string? todoPath = null;
        ArgumentString rebaseCommand = RebaseWorkflow.BuildRebase(configuration);
        if (configuration.Interactive)
        {
            IReadOnlyList<RebaseTodoEntry> commits =
                InteractiveRebaseWorkflow.ListCommits(module, InteractiveRebaseWorkflow.GetRange(configuration));
            if (commits.Count > 0)
            {
                IReadOnlyList<RebaseTodoEntry>? edited =
                    await new InteractiveRebaseWindow(commits).ShowDialog<IReadOnlyList<RebaseTodoEntry>?>(this);
                if (edited is null)
                {
                    return;
                }

                todoPath = Path.Combine(Path.GetTempPath(), $"gitext-rebase-todo-{Guid.NewGuid():N}.txt");
                await File.WriteAllTextAsync(todoPath, InteractiveRebaseWorkflow.BuildTodo(edited));
                rebaseCommand = InteractiveRebaseWorkflow.BuildCommand(configuration, todoPath);
            }
        }

        try
        {
            UiCommands.StartGitCommandProcessDialog(this, rebaseCommand);
        }
        finally
        {
            if (todoPath is not null)
            {
                File.Delete(todoPath);
            }
        }

        if (!IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        UiCommands.RepoChangedNotifier.Notify();
        if (module.InTheMiddleOfRebase() && module.InTheMiddleOfConflictedMerge())
        {
            UiCommands.StartResolveConflictsDialog(this);
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    // Conflicts are left in the working tree; the operation-in-progress banner offers continue/abort.
    private void InitializeRevisionContextMenu()
    {
        MenuItem checkoutRevisionItem = new() { Header = TranslatedStrings.CheckoutRevisionMenu };
        MenuItem resetToRevisionItem = new() { Header = TranslatedStrings.ResetCurrentBranchToRevisionMenu };
        MenuItem resetOtherBranchItem = new() { Header = TranslatedStrings.ResetOtherBranchMenu };
        MenuItem resetSoftItem = new() { Header = TranslatedStrings.ResetSoftToRevisionMenu };
        MenuItem resetMixedItem = new() { Header = TranslatedStrings.ResetMixedToRevisionMenu };
        MenuItem resetKeepItem = new() { Header = TranslatedStrings.ResetKeepToRevisionMenu };
        MenuItem resetMergeItem = new() { Header = TranslatedStrings.ResetMergeToRevisionMenu };
        MenuItem resetHardItem = new() { Header = TranslatedStrings.ResetHardToRevisionMenu };
        MenuItem cherryPickItem = new() { Header = TranslatedStrings.CherryPickMenu };
        MenuItem revertItem = new() { Header = TranslatedStrings.RevertCommitMenu };
        MenuItem diffToolItem = new() { Header = TranslatedStrings.DiffToolRevisionsMenu };
        MenuItem compareItem = new() { Header = TranslatedStrings.CompareRevisionsMenu };
        MenuItem compareToHeadItem = new() { Header = TranslatedStrings.CompareToHeadMenu };
        MenuItem compareToBranchItem = new() { Header = TranslatedStrings.CompareToBranchMenu };
        MenuItem compareToWorkingTreeItem = new() { Header = TranslatedStrings.CompareToWorkingTreeMenu };
        MenuItem fixupItem = new() { Header = TranslatedStrings.CreateFixupCommitMenu };
        MenuItem squashItem = new() { Header = TranslatedStrings.CreateSquashCommitMenu };
        MenuItem amendItem = new() { Header = TranslatedStrings.CreateAmendCommitMenu };
        MenuItem renameRevisionBranchItem = new() { Header = TranslatedStrings.RenameBranchMenu };
        MenuItem copyMenuItem = new()
        {
            Header = TranslatedStrings.CopyMenu,
            ItemsSource = new[]
            {
                CreateCopyItem(TranslatedStrings.CopyFullHashMenu, RevisionCopyKind.FullHash),
                CreateCopyItem(TranslatedStrings.CopyShortHashMenu, RevisionCopyKind.ShortHash),
                CreateCopyItem(TranslatedStrings.CopySubjectMenu, RevisionCopyKind.Subject),
                CreateCopyItem(TranslatedStrings.CopyHashAndSubjectMenu, RevisionCopyKind.HashAndSubject),
                CreateCopyItem(TranslatedStrings.CopyAuthorMenu, RevisionCopyKind.Author)
            }
        };
        compareToHeadItem.Click += (_, _) => CompareSelectedWithHead();
        compareToBranchItem.Click += (_, _) => ThreadHelper.FileAndForget(CompareSelectedWithBranchAsync);
        compareToWorkingTreeItem.Click += (_, _) => CompareSelectedWithWorkingTree();
        fixupItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => PrepareAutosquashCommitAsync(AutosquashCommitKind.Fixup));
        squashItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => PrepareAutosquashCommitAsync(AutosquashCommitKind.Squash));
        amendItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => PrepareAutosquashCommitAsync(AutosquashCommitKind.Amend));
        MenuItem cherryPickOriginItem = new() { Header = TranslatedStrings.CherryPickRecordOriginMenu };
        MenuItem revertNoCommitItem = new() { Header = TranslatedStrings.RevertNoCommitMenu };
        MenuItem cherryPickSelectedItem = new() { Header = TranslatedStrings.CherryPickSelectedMenu };
        MenuItem revertSelectedItem = new() { Header = TranslatedStrings.RevertSelectedMenu };
        MenuItem createTagItem = new() { Header = TranslatedStrings.CreateTagMenu };
        MenuItem archiveRevisionItem = new() { Header = TranslatedStrings.ArchiveRevisionMenu };
        MenuItem bisectStartRangeItem = new() { Header = TranslatedStrings.BisectStartRangeMenu };
        MenuItem bisectGoodItem = new() { Header = TranslatedStrings.BisectGoodSelectedMenu };
        MenuItem bisectBadItem = new() { Header = TranslatedStrings.BisectBadSelectedMenu };
        MenuItem bisectSkipItem = new() { Header = TranslatedStrings.BisectSkipSelectedMenu };
        checkoutRevisionItem.Click += (_, _) => CheckoutSelectedRevision();
        resetOtherBranchItem.Click += (_, _) => ThreadHelper.FileAndForget(ResetOtherBranchAsync);
        resetSoftItem.Click += (_, _) => ResetCurrentBranchToSelectedRevision(ResetMode.Soft);
        resetMixedItem.Click += (_, _) => ResetCurrentBranchToSelectedRevision(ResetMode.Mixed);
        resetKeepItem.Click += (_, _) => ResetCurrentBranchToSelectedRevision(ResetMode.Keep);
        resetMergeItem.Click += (_, _) => ResetCurrentBranchToSelectedRevision(ResetMode.Merge);
        resetHardItem.Click += (_, _) => ResetCurrentBranchToSelectedRevision(ResetMode.Hard);
        resetToRevisionItem.ItemsSource =
            new[] { resetSoftItem, resetMixedItem, resetKeepItem, resetMergeItem, resetHardItem };
        cherryPickItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => RunSelectedRevisionCommandAsync(CommitPickWorkflow.BuildCherryPick));
        revertItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() => RunSelectedRevisionCommandAsync(CommitPickWorkflow.BuildRevert));
        diffToolItem.Click += (_, _) =>
        {
            if (ExternalToolWorkflow.ResolveComparison([.. RevisionGrid.SelectedRevisions]) is ({ } first, { } second))
            {
                OpenDiffTool(first, second);
            }
        };
        compareItem.Click += (_, _) => ShowCompareRevisions();
        cherryPickOriginItem.Click += (_, _) => ThreadHelper.FileAndForget(() =>
            RunSelectedRevisionCommandAsync(CommitPickWorkflow.BuildCherryPickRecordingOrigin));
        revertNoCommitItem.Click += (_, _) =>
            ThreadHelper.FileAndForget(() =>
                RunSelectedRevisionCommandAsync(CommitPickWorkflow.BuildRevertWithoutCommit));
        cherryPickSelectedItem.Click += (_, _) =>
            RunSelectedRevisionsSequence(revisions => CommitPickWorkflow.BuildCherryPickSequence(revisions, false));
        revertSelectedItem.Click += (_, _) =>
            RunSelectedRevisionsSequence(revisions => CommitPickWorkflow.BuildRevertSequence(revisions, true));
        createTagItem.Click += (_, _) => ThreadHelper.FileAndForget(CreateTagAtSelectedRevisionAsync);
        archiveRevisionItem.Click += (_, _) => ArchiveSelectedRevisions();
        bisectStartRangeItem.Click += (_, _) => StartBisectWithSelectedRevisions();
        bisectGoodItem.Click += (_, _) => MarkSelectedRevisionForBisect(GitBisectOption.Good);
        bisectBadItem.Click += (_, _) => MarkSelectedRevisionForBisect(GitBisectOption.Bad);
        bisectSkipItem.Click += (_, _) => MarkSelectedRevisionForBisect(GitBisectOption.Skip);

        ContextMenu menu = new()
        {
            ItemsSource = new[]
            {
                checkoutRevisionItem, resetToRevisionItem, resetOtherBranchItem, compareItem, compareToHeadItem,
                compareToBranchItem, compareToWorkingTreeItem, renameRevisionBranchItem, fixupItem, squashItem,
                amendItem, diffToolItem, copyMenuItem, cherryPickItem, cherryPickOriginItem,
                cherryPickSelectedItem, revertItem, revertNoCommitItem, revertSelectedItem, createTagItem,
                archiveRevisionItem, bisectStartRangeItem, bisectGoodItem, bisectBadItem, bisectSkipItem
            }
        };
        AvaloniaTranslationUtils.NormalizeMenuMnemonics(menu);
        menu.Opening += (_, _) =>
        {
            checkoutRevisionItem.IsEnabled = BranchWorkflow.CanCheckoutRevision(RevisionGrid.SelectedRevision);
            resetToRevisionItem.IsEnabled = ResetWorkflow.CanResetTo(RevisionGrid.SelectedRevision);
            resetOtherBranchItem.IsEnabled = RevisionGrid.SelectedRevisions.Count == 1
                                             && RevisionGrid.SelectedRevision is { ObjectId.IsZeroOrArtificial: false };
            bool canApply = CommitPickWorkflow.CanApply(RevisionGrid.SelectedRevision);
            bool single0 = RevisionGrid.SelectedRevisions.Count == 1;
            compareItem.IsEnabled =
                ExternalToolWorkflow.ResolveComparison([.. RevisionGrid.SelectedRevisions]) is not null;
            compareToHeadItem.IsEnabled = single0 && !RevisionGrid.SelectedRevisions[0].IsArtificial;
            compareToBranchItem.IsEnabled = single0 && !RevisionGrid.SelectedRevisions[0].IsArtificial;
            compareToWorkingTreeItem.IsEnabled = single0 && !RevisionGrid.SelectedRevisions[0].IsArtificial
                                                         && !Module.IsBareRepository();
            bool canPrepareCommit = single0 && !RevisionGrid.SelectedRevisions[0].IsArtificial
                                            && !Module.IsBareRepository() && !_workingTreeOperationInProgress;
            fixupItem.IsEnabled = canPrepareCommit;
            squashItem.IsEnabled = canPrepareCommit;
            amendItem.IsEnabled = canPrepareCommit && Module.GitVersion.SupportAmendCommits;
            copyMenuItem.IsEnabled = RevisionGrid.SelectedRevisions.Count > 0;
            IReadOnlyList<IGitRef> renameableBranches =
                BranchWorkflow.GetRenameableBranches(RevisionGrid.SelectedRevision?.Refs ?? []);
            renameRevisionBranchItem.ItemsSource = renameableBranches.Select(branch =>
            {
                MenuItem item = new() { Header = branch.Name };
                item.Click += (_, _) => ThreadHelper.FileAndForget(() => RenameBranchAsync(branch));
                return item;
            }).ToArray();
            renameRevisionBranchItem.IsEnabled = renameableBranches.Count > 0;
            diffToolItem.IsEnabled =
                ExternalToolWorkflow.ResolveComparison([.. RevisionGrid.SelectedRevisions]) is not null;
            bool single = RevisionGrid.SelectedRevisions.Count == 1;
            bool canApplySequence =
                !single && CommitPickWorkflow.CanApplySequence(Module, RevisionGrid.SelectedRevisions);
            cherryPickItem.IsEnabled = canApply && single;
            cherryPickOriginItem.IsEnabled = canApply && single;
            revertItem.IsEnabled = canApply && single;
            revertNoCommitItem.IsEnabled = canApply && single;
            cherryPickSelectedItem.IsEnabled = canApplySequence;
            revertSelectedItem.IsEnabled = canApplySequence;
            createTagItem.IsEnabled = RevisionGrid.SelectedRevision is { } revision &&
                                      TagWorkflow.CanCreateTag(revision.ObjectId);
            archiveRevisionItem.IsEnabled = RevisionGrid.SelectedRevisions.Count > 0;
            bisectStartRangeItem.IsEnabled = CanStartBisectWithSelectedRevisions() && !Module.InTheMiddleOfBisect();
            bool canMarkBisect = single && RevisionGrid.SelectedRevision is { IsArtificial: false }
                                        && Module.InTheMiddleOfBisect();
            bisectGoodItem.IsEnabled = canMarkBisect;
            bisectBadItem.IsEnabled = canMarkBisect;
            bisectSkipItem.IsEnabled = canMarkBisect;
        };
        RevisionGrid.ContextMenu = menu;
    }

    private bool CanStartBisectWithSelectedRevisions()
    {
        IReadOnlyList<GitRevision> revisions = RevisionGrid.SelectedRevisions;
        return revisions.Count == 2 && revisions.All(revision => !revision.ObjectId.IsZeroOrArtificial)
                                    && revisions[0].ObjectId != revisions[1].ObjectId;
    }

    private void StartBisectWithSelectedRevisions()
    {
        if (!CanStartBisectWithSelectedRevisions() || Module.InTheMiddleOfBisect())
        {
            return;
        }

        IReadOnlyList<GitRevision> revisions = RevisionGrid.SelectedRevisions;
        ObjectId bad = revisions[0].ObjectId;
        ObjectId good = revisions[1].ObjectId;
        string confirmation = string.Format(TranslatedStrings.BisectStartRangeConfirmation, bad, good);
        if (MessageBoxes.Show(this, confirmation, TranslatedStrings.BisectStartMenu, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            RunBisectCommand(Commands.BeginBisect(bad, good));
        }
    }

    private void MarkSelectedRevisionForBisect(GitBisectOption option)
    {
        if (RevisionGrid.SelectedRevisions.Count == 1
            && RevisionGrid.SelectedRevision is { IsArtificial: false } revision)
        {
            RunBisectCommand(Commands.MarkBisect(option, revision.ObjectId));
        }
    }

    private void RunBisectCommand(IGitCommand command)
    {
        if (!UiCommands.StartCommandLineProcessDialog(this, command))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private MenuItem CreateCopyItem(string header, RevisionCopyKind kind)
    {
        MenuItem item = new() { Header = header };
        item.Click += (_, _) => ThreadHelper.FileAndForget(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (Clipboard is { } clipboard && RevisionGrid.SelectedRevisions.Count > 0)
            {
                await clipboard.SetTextAsync(RevisionCopyWorkflow.Format(RevisionGrid.SelectedRevisions, kind));
            }
        });
        return item;
    }

    private void CompareSelectedWithHead()
    {
        IGitModule module = Module;
        ObjectId headId = module.GetCurrentCheckout();
        if (RevisionGrid.SelectedRevision is not { } selected || headId.IsZero)
        {
            return;
        }

        new CompareRevisionsWindow(module, selected, new GitRevision(headId)).Show(this);
    }

    private async Task CompareSelectedWithBranchAsync()
    {
        if (RevisionGrid.SelectedRevisions.Count != 1
            || RevisionGrid.SelectedRevision is not { ObjectId.IsZeroOrArtificial: false } revision)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        IReadOnlyList<IGitRef> branches = module.GetRefs(RefsFilter.Heads | RefsFilter.Remotes);
        if (branches.Count == 0)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoResultsFound);
            return;
        }

        CompareBranchWindow dialog = new(branches);
        IGitRef? selected = await dialog.ShowDialog<IGitRef?>(this);
        if (selected is null || !IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        IGitRef? current = module.GetRefs(RefsFilter.Heads | RefsFilter.Remotes)
            .FirstOrDefault(branch => branch.CompleteName == selected.CompleteName);
        if (current is null || current.ObjectId.IsZeroOrArtificial)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoResultsFound);
            return;
        }

        new CompareRevisionsWindow(module, new GitRevision(current.ObjectId), revision).Show(this);
    }

    private void CompareSelectedWithWorkingTree()
    {
        if (RevisionGrid.SelectedRevisions.Count == 1
            && RevisionGrid.SelectedRevision is { ObjectId.IsZeroOrArtificial: false } revision
            && !Module.IsBareRepository())
        {
            new CompareRevisionsWindow(Module, revision).Show(this);
        }
    }

    private async Task PrepareAutosquashCommitAsync(AutosquashCommitKind kind)
    {
        if (RevisionGrid.SelectedRevisions.Count != 1
            || RevisionGrid.SelectedRevision is not { ObjectId.IsZeroOrArtificial: false } selected
            || Module.IsBareRepository() || _workingTreeOperationInProgress
            || (kind is AutosquashCommitKind.Amend && !Module.GitVersion.SupportAmendCommits))
        {
            return;
        }

        if (!AppSettings.UseFormCommitMessage)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.AutosquashRequiresEditor);
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        try
        {
            GitRevision revision = await Task.Run(() => module.GetRevision(selected.ObjectId));
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            if (!AppSettings.UseFormCommitMessage)
            {
                MessageBoxes.ShowError(this, TranslatedStrings.AutosquashRequiresEditor);
                return;
            }

            if (string.IsNullOrWhiteSpace(revision.Subject))
            {
                MessageBoxes.ShowError(this, TranslatedStrings.AutosquashEmptySubject);
                return;
            }

            string message = CommitWorkflow.CreateAutosquashMessage(revision, kind);
            if (!string.IsNullOrWhiteSpace(workingTreePanel.CommitMessage)
                && MessageBoxes.Show(this, TranslatedStrings.AutosquashReplaceMessage,
                    TranslatedStrings.CommitButton, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            if (!IsCurrentRepositoryLoad(module, loadVersion) || _workingTreeOperationInProgress)
            {
                return;
            }

            workingTreePanel.PrepareAutosquashCommit(message);
            _autosquashTargetModule = module;
            ShowCommitPanel();
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (IsCurrentRepositoryLoad(module, loadVersion))
            {
                MessageBoxes.ShowError(this, exception.ToStringWithData());
            }
        }
    }

    private void ShowCompareRevisions()
    {
        IReadOnlyList<GitRevision> selection = [.. RevisionGrid.SelectedRevisions];
        if (ExternalToolWorkflow.ResolveComparison(selection) is not ({ } first, { } second))
        {
            return;
        }

        GitRevision? older = selection.FirstOrDefault(revision => revision.ObjectId.ToString() == first);
        GitRevision newer = selection.First(revision => revision.ObjectId.ToString() == second);
        older ??= new GitRevision(newer.FirstParentId);
        new CompareRevisionsWindow(Module, older, newer).Show(this);
    }

    private void ArchiveSelectedRevisions()
    {
        IReadOnlyList<GitRevision> revisions = GetSelectedRevisions();
        if (revisions.Count > 2)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.SelectOnlyOneOrTwoRevisions);
            return;
        }

        if (revisions.Count == 0 || revisions.Any(revision => revision.ObjectId.IsArtificial))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoRevision);
            return;
        }

        UiCommands.StartArchiveDialog(this, revisions[0], revisions.Count == 2 ? revisions[1] : null);
    }

    private void ResetCurrentBranchToSelectedRevision(ResetMode mode)
    {
        if (RevisionGrid.SelectedRevision is not { } revision || !ResetWorkflow.CanResetTo(revision))
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        if (mode == ResetMode.Hard
            && MessageBoxes.Show(
                this,
                TranslatedStrings.ConfirmHardResetToRevision,
                TranslatedStrings.ResetHardToRevisionTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        if (IsCurrentRepositoryLoad(module, loadVersion))
        {
            RunRemoteCommand(ResetWorkflow.BuildResetTo(revision, mode));
        }
    }

    private async Task ResetOtherBranchAsync()
    {
        if (RevisionGrid.SelectedRevisions.Count != 1
            || RevisionGrid.SelectedRevision is not { ObjectId.IsZeroOrArtificial: false } revision)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        IReadOnlyList<IGitRef> branches = BranchWorkflow.GetResettableBranches(
            module.GetRefs(RefsFilter.Heads), module.GetWorktrees(), revision.ObjectId);
        if (branches.Count == 0)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.ResetOtherBranchNone);
            return;
        }

        ResetOtherBranchWindow dialog = new(branches, revision.ObjectId);
        IGitRef? selected = await dialog.ShowDialog<IGitRef?>(this);
        if (selected is null || !IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        if (MessageBoxes.Show(
                this,
                string.Format(TranslatedStrings.ResetOtherBranchConfirmation,
                    selected.Name, selected.ObjectId, revision.ObjectId),
                TranslatedStrings.ResetOtherBranchMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes
            || !IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        IGitRef? current = BranchWorkflow.GetResettableBranches(
                module.GetRefs(RefsFilter.Heads), module.GetWorktrees(), revision.ObjectId)
            .FirstOrDefault(branch =>
                branch.CompleteName == selected.CompleteName && branch.ObjectId == selected.ObjectId);
        if (current is null)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.ResetOtherBranchChanged);
            return;
        }

        RunBranchCommand(Commands.ResetOtherBranch(current.Name, revision.ObjectId));
    }

    private void CheckoutSelectedRevision()
    {
        if (RevisionGrid.SelectedRevision is { } revision && BranchWorkflow.CanCheckoutRevision(revision))
        {
            RunBranchCommand(BranchWorkflow.BuildCheckoutRevision(revision.ObjectId));
        }
    }

    private Task CreateTagAtSelectedRefAsync()
    {
        return CreateTagAsync(repoObjectsTree.SelectedRef?.ObjectId);
    }

    private Task CreateTagAtSelectedRevisionAsync()
    {
        return CreateTagAsync(RevisionGrid.SelectedRevision?.ObjectId);
    }

    private async Task CreateTagAsync(ObjectId? objectId)
    {
        if (objectId is not { } target || !TagWorkflow.CanCreateTag(target))
        {
            return;
        }

        TagOptionsWindow dialog = new(target);
        TagConfiguration? configuration = await dialog.ShowDialog<TagConfiguration?>(this);
        if (configuration is null)
        {
            return;
        }

        TagConfiguration tagConfiguration = configuration with { ObjectId = target };
        IGitModule module = Module;
        string? validationError = TagWorkflow.ValidateCreate(module, tagConfiguration);
        if (validationError is not null)
        {
            MessageBoxes.ShowError(this, validationError);
            return;
        }

        string? messageFileName = tagConfiguration.Operation.CanProvideMessage() ? Path.GetTempFileName() : null;
        try
        {
            if (messageFileName is not null)
            {
                File.WriteAllText(messageFileName, tagConfiguration.Message);
            }

            RunBranchCommand(TagWorkflow.BuildCreate(tagConfiguration, messageFileName, module.GetPathForGitExecution));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
        finally
        {
            if (messageFileName is not null && File.Exists(messageFileName))
            {
                File.Delete(messageFileName);
            }
        }
    }

    private void DeleteSelectedTag()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !TagWorkflow.CanDeleteTag(gitRef))
        {
            return;
        }

        if (MessageBoxes.Show(
                this,
                string.Format(TranslatedStrings.ConfirmDeleteTag, gitRef.Name),
                TranslatedStrings.DeleteTagMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            RunBranchCommand(TagWorkflow.BuildDelete(gitRef.Name));
        }
    }

    private async Task RunSelectedRevisionCommandAsync(
        Func<IGitModule, GitRevision, int, ArgumentString> buildCommand)
    {
        if (RevisionGrid.SelectedRevision is not { } revision || !CommitPickWorkflow.CanApply(revision))
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        int mainlineParent = 1;
        int parentCount;
        try
        {
            parentCount = module.GetParents(revision.ObjectId).Count;
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
            return;
        }

        if (parentCount > 1)
        {
            TextPromptWindow prompt = new(
                TranslatedStrings.MainlineParentPromptTitle,
                string.Format(TranslatedStrings.MainlineParentPrompt, parentCount),
                mainlineParent.ToString());
            string? parentText = await prompt.ShowDialog<string?>(this);
            if (parentText is null || !IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            if (!int.TryParse(parentText, out mainlineParent) || mainlineParent < 1 || mainlineParent > parentCount)
            {
                MessageBoxes.ShowError(this, string.Format(TranslatedStrings.InvalidMainlineParentError, parentCount));
                return;
            }
        }

        if (IsCurrentRepositoryLoad(module, loadVersion))
        {
            RunRemoteCommand(buildCommand(module, revision, mainlineParent));
        }
    }

    private void OpenDiffTool(string firstRevision, string secondRevision)
    {
        IGitModule module = Module;
        if (ExternalToolWorkflow.GetConfiguredDiffTool(module) is null)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoDiffToolConfiguredError);
            return;
        }

        try
        {
            module.OpenWithDifftoolDirDiff(firstRevision, secondRevision, null);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private void RunSelectedRevisionsSequence(Func<IReadOnlyList<GitRevision>, ArgumentString> buildCommand)
    {
        IReadOnlyList<GitRevision> revisions = [.. RevisionGrid.SelectedRevisions];
        IGitModule module = Module;
        if (!CommitPickWorkflow.CanApplySequence(module, revisions))
        {
            return;
        }

        RunRemoteCommand(buildCommand(revisions));
        if (module.InTheMiddleOfConflictedMerge())
        {
            UiCommands.StartResolveConflictsDialog(this);
        }
    }

    private void RunSelectedStash(Func<GitStash, ArgumentString> buildCommand)
    {
        if (repoObjectsTree.SelectedStash is { } stash)
        {
            IGitModule module = Module;
            long loadVersion = _repositoryLoadVersion;
            UiCommands.StartGitCommandProcessDialog(this, buildCommand(stash));
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            if (module.InTheMiddleOfConflictedMerge()
                && MessageBoxes.Show(
                    this,
                    TranslatedStrings.OfferResolveStashConflicts,
                    TranslatedStrings.ResolveMergeConflicts,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                UiCommands.StartResolveConflictsDialog(this, false);
            }

            if (IsCurrentRepositoryLoad(module, loadVersion))
            {
                UiCommands.RepoChangedNotifier.Notify();
            }
        }
    }

    private async Task ShowStashManagerAsync()
    {
        IGitModule module = Module;
        StashManagerWindow dialog = new(module, module.GetStashes(true));
        StashManagerResult? result = await dialog.ShowDialog<StashManagerResult?>(this);
        if (result is null)
        {
            return;
        }

        switch (result.Action)
        {
            case StashManagerAction.Apply when result.Stash is not null:
                UiCommands.StartGitCommandProcessDialog(this, StashWorkflow.BuildApply(result.Stash));
                break;
            case StashManagerAction.Pop when result.Stash is not null:
                UiCommands.StartGitCommandProcessDialog(this, StashWorkflow.BuildPop(result.Stash));
                break;
            case StashManagerAction.Drop when result.Stash is not null:
                if (AppSettings.DontConfirmStashDrop
                    || MessageBoxes.Show(this, string.Format(TranslatedStrings.ConfirmStashDrop, result.Stash.Name),
                        TranslatedStrings.StashDropConfirmTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                {
                    UiCommands.StartGitCommandProcessDialog(this, StashWorkflow.BuildDrop(result.Stash));
                }

                break;
            case StashManagerAction.Clear:
                if (MessageBoxes.Show(this, TranslatedStrings.ConfirmStashClear,
                        TranslatedStrings.StashDropConfirmTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                {
                    UiCommands.StartGitCommandProcessDialog(this, StashWorkflow.BuildClear());
                }

                break;
        }

        UiCommands.RepoChangedNotifier.Notify();
    }

    private void DropSelectedStash()
    {
        if (repoObjectsTree.SelectedStash is not { } stash)
        {
            return;
        }

        if (AppSettings.DontConfirmStashDrop
            || MessageBoxes.Show(this, string.Format(TranslatedStrings.ConfirmStashDrop, stash.Name),
                TranslatedStrings.StashDropConfirmTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            RunRemoteCommand(StashWorkflow.BuildDrop(stash));
        }
    }

    private async Task StashChangesAsync(IReadOnlyList<string>? selectedFiles = null)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        int changedFileCount = selectedFiles?.Count ?? workingTreePanel.ChangedCount;
        string? error = StashWorkflow.ValidateSave(changedFileCount);
        if (error is not null)
        {
            lblStatus.Text = error;
            MessageBoxes.ShowError(this, error);
            return;
        }

        TextPromptWindow prompt = new(TranslatedStrings.StashChangesMenu, TranslatedStrings.StashMessagePrompt);
        string? message = await prompt.ShowDialog<string?>(this);
        if (message is null)
        {
            return;
        }

        RunRemoteCommand(StashWorkflow.BuildSave(
            AppSettings.IncludeUntrackedFilesInManualStash,
            AppSettings.StashKeepIndex,
            message,
            selectedFiles));
    }

    private async Task StashStagedAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (!Module.GitVersion.SupportStashStaged)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.StashStagedMenu + ": git >= 2.35 required.");
            return;
        }

        string? error = StashWorkflow.ValidateSave(workingTreePanel.StagedCount);
        if (error is not null)
        {
            lblStatus.Text = error;
            MessageBoxes.ShowError(this, error);
            return;
        }

        TextPromptWindow prompt = new(TranslatedStrings.StashStagedMenu, TranslatedStrings.StashMessagePrompt);
        string? message = await prompt.ShowDialog<string?>(this);
        if (message is null)
        {
            return;
        }

        RunRemoteCommand(StashWorkflow.BuildSaveStaged(message));
    }

    private async Task ConfigureStashOptionsAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        StashOptionsWindow dialog = new(
            AppSettings.IncludeUntrackedFilesInManualStash,
            AppSettings.StashKeepIndex);
        ManualStashOptions? options = await dialog.ShowDialog<ManualStashOptions?>(this);
        if (options is not null)
        {
            AppSettings.IncludeUntrackedFilesInManualStash = options.IncludeUntrackedFiles;
            AppSettings.StashKeepIndex = options.KeepIndex;
        }
    }

    private void RunBranchCommand(IGitCommand command)
    {
        bool isCheckout = command.Arguments.Contains("checkout ", StringComparison.Ordinal);
        RunWithLifecycleScripts(
            isCheckout ? ScriptEvent.BeforeCheckout : ScriptEvent.None,
            isCheckout ? ScriptEvent.AfterCheckout : ScriptEvent.None,
            () => UiCommands.StartCommandLineProcessDialog(this, command));
    }

    private void CheckoutSelectedRef(LocalChangesAction localChanges = LocalChangesAction.DontChange)
    {
        if (repoObjectsTree.SelectedRef is { } gitRef && BranchWorkflow.CanCheckout(gitRef))
        {
            RunBranchCommand(BranchWorkflow.BuildCheckout(gitRef, localChanges));
        }
    }

    private void CheckoutSelectedRefWithStash()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !BranchWorkflow.CanCheckout(gitRef))
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        bool hasLocalChanges = module.IsDirtyDir();
        if (hasLocalChanges
            && !UiCommands.StartGitCommandProcessDialog(
                this,
                StashWorkflow.BuildSave(
                    AppSettings.IncludeUntrackedFilesInAutoStash,
                    false,
                    string.Empty)))
        {
            return;
        }

        if (!IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        bool checkoutSucceeded = UiCommands.StartCommandLineProcessDialog(this, BranchWorkflow.BuildCheckout(gitRef));
        if (!IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        if (!checkoutSucceeded)
        {
            if (hasLocalChanges)
            {
                MessageBoxes.Show(
                    this,
                    TranslatedStrings.CheckoutFailedChangesStashed,
                    TranslatedStrings.CheckoutBranchStashChangesMenu,
                    MessageBoxButtons.Ok,
                    MessageBoxIcon.Information);
            }

            UiCommands.RepoChangedNotifier.Notify();
            return;
        }

        if (hasLocalChanges
            && MessageBoxes.Show(
                this,
                string.Format(TranslatedStrings.ConfirmReapplyStashedChanges, gitRef.Name),
                TranslatedStrings.CheckoutBranchStashChangesMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            UiCommands.StartGitCommandProcessDialog(this, StashWorkflow.BuildApplyLatest());
        }

        UiCommands.RepoChangedNotifier.Notify();
    }

    private void CheckoutSelectedRefWithReset()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !BranchWorkflow.CanCheckout(gitRef))
        {
            return;
        }

        string confirmation = string.Format(TranslatedStrings.ConfirmCheckoutDiscardChanges, gitRef.Name);
        if (MessageBoxes.Show(
                this,
                confirmation,
                TranslatedStrings.CheckoutBranchDiscardChangesMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            RunBranchCommand(BranchWorkflow.BuildCheckout(gitRef, LocalChangesAction.Reset));
        }
    }

    private void DeleteSelectedBranch()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !BranchWorkflow.CanDelete(gitRef))
        {
            return;
        }

        if (ShowBranchWorktreeWarning(gitRef))
        {
            return;
        }

        if (MessageBoxes.Show(this, string.Format(TranslatedStrings.ConfirmDeleteBranch, gitRef.Name),
                TranslatedStrings.DeleteBranchMenu, MessageBoxButtons.YesNo, MessageBoxIcon.Question) ==
            DialogResult.Yes)
        {
            RunBranchCommand(BranchWorkflow.BuildDelete(gitRef, false));
        }
    }

    private void DeleteSelectedRemoteBranch()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !BranchWorkflow.CanDeleteRemoteBranch(gitRef))
        {
            return;
        }

        string confirmation =
            string.Format(TranslatedStrings.ConfirmDeleteRemoteBranch, gitRef.LocalName, gitRef.Remote);
        if (MessageBoxes.Show(
                this,
                confirmation,
                TranslatedStrings.DeleteRemoteBranchMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            IGitModule module = Module;
            IGitRef? trackingBranch = BranchWorkflow.FindTrackingBranch(gitRef, module.GetRefs(RefsFilter.Heads));
            bool trackingBranchCanBeDeleted = trackingBranch is { IsSelected: false }
                                              && BranchWorkflow.FindWorktreeUsingBranch(trackingBranch,
                                                  module.GetWorktrees()) is null;
            if (!UiCommands.StartCommandLineProcessDialog(this, BranchWorkflow.BuildDeleteRemoteBranch(gitRef))
                || !ReferenceEquals(Module, module))
            {
                return;
            }

            if (trackingBranchCanBeDeleted
                && trackingBranch is not null
                && MessageBoxes.Show(
                    this,
                    string.Format(TranslatedStrings.ConfirmDeleteLocalTrackingBranch, trackingBranch.Name),
                    TranslatedStrings.DeleteRemoteBranchMenu,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                RunBranchCommand(BranchWorkflow.BuildDelete(trackingBranch, false));
            }
        }
    }

    private void ForceDeleteSelectedBranch()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef || !BranchWorkflow.CanForceDelete(gitRef))
        {
            return;
        }

        if (ShowBranchWorktreeWarning(gitRef))
        {
            return;
        }

        string confirmation = string.Format(TranslatedStrings.ConfirmForceDeleteBranch, gitRef.Name);
        if (MessageBoxes.Show(
                this,
                confirmation,
                TranslatedStrings.ForceDeleteBranchMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            RunBranchCommand(BranchWorkflow.BuildDelete(gitRef, true));
        }
    }

    private bool ShowBranchWorktreeWarning(IGitRef gitRef)
    {
        GitWorktree? worktree = BranchWorkflow.FindWorktreeUsingBranch(gitRef, Module.GetWorktrees());
        if (worktree is null)
        {
            return false;
        }

        string message = string.Format(TranslatedStrings.BranchCheckedOutInWorktree, gitRef.Name, worktree.Path);
        MessageBoxes.Show(this, message, TranslatedStrings.DeleteBranchMenu, MessageBoxButtons.Ok,
            MessageBoxIcon.Warning);
        return true;
    }

    private async Task RenameSelectedBranchAsync()
    {
        if (repoObjectsTree.SelectedRef is not { } gitRef)
        {
            return;
        }

        await RenameBranchAsync(gitRef);
    }

    private async Task RenameBranchAsync(IGitRef gitRef)
    {
        if (!BranchWorkflow.CanRename(gitRef))
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        Func<string, string>? normaliseBranchName = null;
        if (AppSettings.AutoNormaliseBranchName)
        {
            IGitBranchNameNormaliser branchNameNormaliser = UiCommands.GetRequiredService<IGitBranchNameNormaliser>();
            GitBranchNameOptions options = new(AppSettings.AutoNormaliseSymbol);
            normaliseBranchName = branchName =>
                BranchWorkflow.NormaliseBranchName(branchName, branchNameNormaliser, options);
        }

        TextPromptWindow prompt = new(
            TranslatedStrings.RenameBranchMenu,
            TranslatedStrings.BranchNamePrompt,
            gitRef.Name,
            normaliseBranchName);
        string? enteredName = await prompt.ShowDialog<string?>(this);
        if (enteredName is null)
        {
            return;
        }

        string newName = enteredName.Trim();
        if (newName == gitRef.Name || !IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        string? error = BranchWorkflow.ValidateNewBranchName(module, newName);
        if (error is not null)
        {
            MessageBoxes.ShowError(this, error);
            return;
        }

        bool succeeded =
            UiCommands.StartGitCommandProcessDialog(this, BranchWorkflow.BuildRename(gitRef.Name, newName));
        if (succeeded && IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task CreateBranchAtSelectionAsync(bool checkout)
    {
        IGitRef? selectedRef = repoObjectsTree.SelectedRef;
        GitRevision? selectedRevision = RevisionGrid.SelectedRevision;
        ObjectId? startPoint = selectedRef?.ObjectId ?? selectedRevision?.ObjectId;
        if (startPoint is null)
        {
            return;
        }

        string title = checkout
            ? TranslatedStrings.CreateBranchMenu
            : TranslatedStrings.CreateBranchWithoutCheckoutMenu;
        string suggestedName = BranchWorkflow.GetSuggestedBranchName(selectedRef, selectedRevision);
        TextPromptWindow prompt = new(title, TranslatedStrings.BranchNamePrompt, suggestedName);
        string? name = await prompt.ShowDialog<string?>(this);
        if (name is null)
        {
            return;
        }

        IGitModule module = Module;
        string? error = BranchWorkflow.ValidateNewBranchName(module, name);
        if (error is not null)
        {
            MessageBoxes.ShowError(this, error);
            return;
        }

        bool succeeded =
            UiCommands.StartGitCommandProcessDialog(this, BranchWorkflow.BuildCreate(name, startPoint.Value, checkout));
        if (!succeeded)
        {
            return;
        }

        UiCommands.RepoChangedNotifier.Notify();
    }

    private async Task CreateOrphanBranchAtSelectionAsync()
    {
        IGitRef? selectedRef = repoObjectsTree.SelectedRef;
        GitRevision? selectedRevision = RevisionGrid.SelectedRevision;
        ObjectId? startPoint = selectedRef?.ObjectId ?? selectedRevision?.ObjectId;
        if (startPoint is null)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        TextPromptWindow prompt = new(
            TranslatedStrings.CreateOrphanBranchMenu,
            TranslatedStrings.BranchNamePrompt,
            BranchWorkflow.GetSuggestedBranchName(selectedRef, selectedRevision));
        string? name = await prompt.ShowDialog<string?>(this);
        if (name is null || !IsCurrentRepositoryLoad(module, loadVersion))
        {
            return;
        }

        string? error = BranchWorkflow.ValidateNewBranchName(module, name);
        if (error is not null)
        {
            MessageBoxes.ShowError(this, error);
            return;
        }

        bool succeeded = UiCommands.StartGitCommandProcessDialog(
            this,
            BranchWorkflow.BuildCreateOrphan(name.Trim(), startPoint.Value));
        if (succeeded && IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private void CommitStagedChanges(CommitRequest request)
    {
        if (_workingTreeOperationInProgress)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        int stagedCount = workingTreePanel.StagedCount;

        try
        {
            switch (workingTreePanel.IsAutosquashCommitPrepared)
            {
                case true when !ReferenceEquals(_autosquashTargetModule, module):
                    MessageBoxes.ShowError(this, TranslatedStrings.AutosquashRepositoryChanged);
                    return;
                case true when !request.UseExplicitCommitMessage:
                    MessageBoxes.ShowError(this, TranslatedStrings.AutosquashRequiresEditor);
                    return;
                case true when request.Amend:
                    MessageBoxes.ShowError(this, TranslatedStrings.AutosquashConflictingAmend);
                    return;
            }

            RepositoryOperationState state = GetRepositoryOperationState(module);
            string? error = CommitWorkflow.Validate(request, stagedCount, state.Operation == RepositoryOperation.Merge,
                state.HasUnresolvedConflicts);
            if (error is not null)
            {
                lblStatus.Text = error;
                MessageBoxes.ShowError(this, error);
                return;
            }

            foreach (string warning in request.UseExplicitCommitMessage
                         ? CommitWorkflow.GetMessageValidationWarnings(request.Message)
                         : [])
            {
                if (MessageBoxes.Show(
                        this,
                        warning,
                        TranslatedStrings.CommitValidationCaption,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Asterisk) != DialogResult.Yes)
                {
                    return;
                }
            }

            if (!AppSettings.DontConfirmCommitIfNoBranch
                && string.IsNullOrEmpty(module.GetSelectedBranch(true))
                && !module.InTheMiddleOfRebase()
                && MessageBoxes.Show(
                    this,
                    TranslatedStrings.ErrorInstructionNotOnBranch,
                    TranslatedStrings.ErrorCaptionNotOnBranch,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            if (request.Amend
                && !AppSettings.DontConfirmAmend.Value
                && MessageBoxes.Show(
                    this,
                    TranslatedStrings.AmendCommitConfirmation,
                    TranslatedStrings.AmendCommitCaption,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            if (request.UseExplicitCommitMessage
                && !(workingTreePanel.IsAutosquashCommitPrepared &&
                     CommitWorkflow.IsFixupOrSquashMessage(request.Message)))
            {
                AppSettings.LastCommitMessage = request.Message;
            }

            CommitMessageManager messageManager = new(new Control(), module.WorkingDirGitDir, module.CommitEncoding);
            if (request.UseExplicitCommitMessage)
            {
                ThreadHelper.JoinableTaskFactory.Run(() => messageManager.WriteCommitMessageToFileAsync(
                    request.Message,
                    CommitMessageType.Normal,
                    usingCommitTemplate: request.UsingCommitTemplate,
                    ensureCommitMessageSecondLineEmpty: AppSettings.EnsureCommitMessageSecondLineEmpty));
            }

            IScriptsRunner scriptsRunner = UiCommands.GetRequiredService<IScriptsRunner>();
            if (!scriptsRunner.RunEventScripts(ScriptEvent.BeforeCommit, this))
            {
                return;
            }

            ArgumentString arguments = CommitWorkflow.BuildCommand(request, stagedCount,
                messageManager.CommitMessagePath, module.GetPathForGitExecution);
            bool succeeded = UiCommands.StartGitCommandProcessDialog(this, arguments);

            if (IsCurrentRepositoryLoad(module, loadVersion))
            {
                UiCommands.RepoChangedNotifier.Notify();
            }

            if (succeeded)
            {
                scriptsRunner.RunEventScripts(ScriptEvent.AfterCommit, this);
                ThreadHelper.JoinableTaskFactory.Run(messageManager.ResetCommitMessageAsync);
                workingTreePanel.ResetCommitOptions();
                _autosquashTargetModule = null;
                LoadCommitOptions(module, loadVersion, false);
                if (request.PushAfterCommit)
                {
                    ThreadHelper.FileAndForget(PushWithOptionsAsync);
                }
            }
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private void IgnoreSelectedFiles()
    {
        string[] paths =
        [
            .. workingTreePanel.SelectedItems
                .Where(item => item is { IsTracked: false, IsNew: true })
                .Select(item => item.Name)
        ];
        if (paths.Length == 0)
        {
            return;
        }

        try
        {
            IgnoreWorkflow.AddToGitIgnore(Module.WorkingDir, paths);
            UiCommands.RepoChangedNotifier.Notify();
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private async Task GoToCommitAsync()
    {
        if (!repositoryWorkspace.IsVisible)
        {
            return;
        }

        IGitModule module = Module;
        TextPromptWindow prompt = new(TranslatedStrings.GoToCommitMenu, TranslatedStrings.GoToCommitPrompt, "HEAD");
        string? expression = (await prompt.ShowDialog<string?>(this))?.Trim();
        if (string.IsNullOrEmpty(expression) || !ReferenceEquals(Module, module))
        {
            return;
        }

        ObjectId objectId;
        try
        {
            objectId = await Task.Run(() => module.RevParse(expression));
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
            return;
        }

        if (objectId.IsZero)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoResultsFound);
            return;
        }

        RevisionGrid.SelectRevision(objectId);
        if (RevisionGrid.SelectedRevision?.ObjectId != objectId)
        {
            MessageBoxes.ShowError(this,
                string.Format(TranslatedStrings.GoToCommitNotLoaded, objectId.ToShortString()));
        }
    }

    private void GoToSuperproject()
    {
        if (Module.SuperprojectModule?.WorkingDir is { } superprojectDir)
        {
            OpenRepository(superprojectDir);
        }
    }

    private void ShowCommitPanel()
    {
        if (!repositoryWorkspace.IsVisible)
        {
            return;
        }

        SetSplitViewVisible(true);
        fileListTabs.SelectedItem = workingTreeTab;
        workingTreePanel.FocusCommitMessage();
    }

    private void SetLeftPanelVisible(bool visible)
    {
        if (repoObjectsTree.IsVisible != visible)
        {
            if (!visible)
            {
                _leftPanelWidth = repositoryWorkspace.ColumnDefinitions[0].Width;
            }

            repoObjectsTree.IsVisible = visible;
            leftPanelSplitter.IsVisible = visible;
            repositoryWorkspace.ColumnDefinitions[0].Width = visible ? _leftPanelWidth : new GridLength(0);
            repositoryWorkspace.ColumnDefinitions[1].Width = visible ? _leftSplitterWidth : new GridLength(0);
        }

        showLeftPanelMenuItem.IsChecked = visible;
    }

    private void SetSplitViewVisible(bool visible)
    {
        if (detailsPanel.IsVisible != visible)
        {
            if (!visible)
            {
                _detailsHeight = revisionWorkspace.RowDefinitions[2].Height;
            }

            detailsPanel.IsVisible = visible;
            detailsSplitter.IsVisible = visible;
            revisionWorkspace.RowDefinitions[1].Height = visible ? _detailsSplitterHeight : new GridLength(0);
            revisionWorkspace.RowDefinitions[2].Height = visible ? _detailsHeight : new GridLength(0);
        }

        showSplitViewMenuItem.IsChecked = visible;
        if (AppSettings.ShowSplitViewLayout != visible)
        {
            AppSettings.ShowSplitViewLayout = visible;
        }
    }

    private void LoadAmendMessage(bool isAmend)
    {
        if (!isAmend
            || !AppSettings.UseFormCommitMessage
            || !string.IsNullOrWhiteSpace(workingTreePanel.CommitMessage))
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        ThreadHelper.FileAndForget(async () =>
        {
            string? lastMessage = module.GetPreviousCommitMessages(1, "HEAD", string.Empty).FirstOrDefault();
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!string.IsNullOrEmpty(lastMessage)
                && IsCurrentRepositoryLoad(module, loadVersion)
                && string.IsNullOrWhiteSpace(workingTreePanel.CommitMessage))
            {
                workingTreePanel.SetCommitMessage(lastMessage);
            }
        });
    }

    private void LoadCommitOptions(IGitModule module, long loadVersion, bool loadTemplates)
    {
        if (loadTemplates)
        {
            LoadCommitTemplates(module, loadVersion, false);
        }

        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                int messageCount = AppSettings.CommitDialogNumberOfPreviousMessages;
                IReadOnlyList<CommitMessageHistoryItem> messages = messageCount > 0
                    ? CommitWorkflow.BuildMessageHistory(
                        module.GetPreviousCommitMessages(messageCount, "HEAD", string.Empty),
                        AppSettings.LastCommitMessage,
                        messageCount)
                    : [];
                string pendingMessage = string.Empty;
                if (AppSettings.UseFormCommitMessage)
                {
                    CommitMessageManager pendingMessageManager =
                        new(new Control(), module.WorkingDirGitDir, module.CommitEncoding);
                    if (pendingMessageManager.IsMergeCommit)
                    {
                        pendingMessage = await pendingMessageManager.GetMergeOrCommitMessageAsync();
                    }
                }

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!IsCurrentRepositoryLoad(module, loadVersion))
                {
                    return;
                }

                if (!string.IsNullOrWhiteSpace(pendingMessage) &&
                    string.IsNullOrWhiteSpace(workingTreePanel.CommitMessage))
                {
                    workingTreePanel.SetCommitMessage(pendingMessage);
                }

                workingTreePanel.SetCommitHistory(messages);
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (IsCurrentRepositoryLoad(module, loadVersion))
                {
                    MessageBoxes.ShowError(this, exception.ToStringWithData());
                }
            }
        });
    }

    private string? ExpandCommitTemplate(CommitTemplateItem template)
    {
        try
        {
            return CommitWorkflow.ExpandTemplate(template, Module.GetSelectedBranch());
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
            return null;
        }
    }

    private void LoadCommitTemplates(IGitModule module, long loadVersion, bool preserveSelection)
    {
        long templateLoadVersion = ++_commitTemplateLoadVersion;
        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                CommitTemplateManager templateManager = new(() => module);
                List<CommitTemplateItem> templates =
                [
                    .. templateManager.RegisteredTemplates,
                    .. (CommitTemplateItem.LoadFromSettings() ?? [])
                    .Where(template => !string.IsNullOrEmpty(template.Name))
                ];
                Exception? gitTemplateLoadError = null;
                string? gitTemplate = null;
                try
                {
                    gitTemplate = templateManager.LoadGitCommitTemplate();
                }
                catch (Exception exception)
                {
                    gitTemplateLoadError = exception;
                }

                if (!string.IsNullOrEmpty(gitTemplate))
                {
                    templates.Insert(0,
                        new CommitTemplateItem(TranslatedStrings.GitCommitTemplate, gitTemplate, null, false));
                }

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!IsCurrentRepositoryLoad(module, loadVersion) || templateLoadVersion != _commitTemplateLoadVersion)
                {
                    return;
                }

                workingTreePanel.SetCommitTemplates(templates, preserveSelection);
                if (gitTemplateLoadError is not null)
                {
                    MessageBoxes.ShowError(this, gitTemplateLoadError.ToStringWithData());
                }
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (IsCurrentRepositoryLoad(module, loadVersion) && templateLoadVersion == _commitTemplateLoadVersion)
                {
                    MessageBoxes.ShowError(this, exception.ToStringWithData());
                }
            }
        });
    }

    private void DiscardSelectedChanges()
    {
        GitItemStatus[] selectedItems = [.. workingTreePanel.SelectedItems];
        string? confirmation = ResetWorkflow.BuildDiscardConfirmation(selectedItems);
        if (_workingTreeOperationInProgress
            || confirmation is null
            || MessageBoxes.Show(this, confirmation, TranslatedStrings.ResetChangesCaption, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        RunWorkingTreeReset(module =>
            ResetWorkflow.Discard(module, selectedItems, new FullPathResolver(() => module.WorkingDir),
                out string output)
                ? string.Empty
                : output);
    }

    private void SetWorkingTreeFileFlag(WorkingTreeFileFlag flag, bool enabled)
    {
        if (_workingTreeOperationInProgress)
        {
            return;
        }

        GitItemStatus[] selectedFiles = [.. IndexFileFlagsWorkflow.GetEligibleFiles(workingTreePanel.SelectedItems)];
        if (selectedFiles.Length == 0)
        {
            return;
        }

        if (enabled)
        {
            workingTreePanel.ShowIndexFlaggedFiles = true;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        _workingTreeOperationInProgress = true;
        workingTreePanel.SetOperationInProgress(true);
        ThreadHelper.FileAndForget(async () =>
        {
            bool succeeded = false;
            string output;
            try
            {
                (succeeded, output) =
                    await Task.Run(() => IndexFileFlagsWorkflow.Apply(module, selectedFiles, flag, enabled));
            }
            catch (Exception exception)
            {
                output = exception.ToStringWithData();
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!ReferenceEquals(Module, module))
            {
                return;
            }

            _workingTreeOperationInProgress = false;
            workingTreePanel.SetOperationInProgress(false);
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            LoadWorkingTreeStatus(module, loadVersion);
            UiCommands.RepoChangedNotifier.Notify();

            if (!succeeded || !string.IsNullOrWhiteSpace(output))
            {
                string errorMessage = string.IsNullOrWhiteSpace(output) ? TranslatedStrings.Error : output;
                lblStatus.Text = errorMessage;
                MessageBoxes.ShowError(this, errorMessage);
            }
        });
    }

    private void ResetAllChanges()
    {
        if (_workingTreeOperationInProgress
            || MessageBoxes.Show(this, TranslatedStrings.ConfirmResetAllChanges, TranslatedStrings.ResetChangesCaption,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        RunWorkingTreeReset(module => ResetWorkflow.ResetAll(module) ? string.Empty : TranslatedStrings.Error);
    }

    private void RunWorkingTreeReset(Func<IGitModule, string> reset)
    {
        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        _workingTreeOperationInProgress = true;
        workingTreePanel.SetOperationInProgress(true);

        ThreadHelper.FileAndForget(async () =>
        {
            string error;
            try
            {
                error = reset(module);
            }
            catch (Exception exception)
            {
                error = exception.ToStringWithData();
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            _workingTreeOperationInProgress = false;
            workingTreePanel.SetOperationInProgress(false);
            LoadWorkingTreeStatus(module, loadVersion);
            UiCommands.RepoChangedNotifier.Notify();

            if (error.Length > 0)
            {
                lblStatus.Text = error;
                MessageBoxes.ShowError(this, error);
            }
        });
    }

    private void ApplyWorkingTreeChanges(bool stage)
    {
        if (_workingTreeOperationInProgress || workingTreePanel.SelectedItems.Count == 0)
        {
            return;
        }

        IGitModule module = Module;
        GitItemStatus[] selectedItems = [.. workingTreePanel.SelectedItems];
        long loadVersion = _repositoryLoadVersion;
        _workingTreeOperationInProgress = true;
        workingTreePanel.SetOperationInProgress(true);

        ThreadHelper.FileAndForget(async () =>
        {
            bool succeeded = false;
            string output;
            try
            {
                succeeded = stage
                    ? module.StageFiles(selectedItems, out output)
                    : module.UnstageFiles(selectedItems, out output);
            }
            catch (Exception exception)
            {
                output = exception.ToStringWithData();
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            _workingTreeOperationInProgress = false;
            workingTreePanel.SetOperationInProgress(false);
            LoadWorkingTreeStatus(module, loadVersion);

            if (!succeeded)
            {
                string errorMessage = string.IsNullOrWhiteSpace(output) ? TranslatedStrings.Error : output;
                lblStatus.Text = errorMessage;
                MessageBoxes.ShowError(this, errorMessage);
            }
        });
    }

    private void DiscardSelectedLines()
    {
        if (_workingTreeOperationInProgress
            || fileListTabs.SelectedItem != workingTreeTab
            || workingTreePanel.SelectedItem is not { } item
            || !ReferenceEquals(_workingTreeDiffItem, item))
        {
            return;
        }

        IGitModule module = Module;
        byte[]? patch = PartialStageWorkflow.CreateDiscardPatch(
            module,
            item,
            fileViewer.Text,
            fileViewer.SelectionPosition,
            fileViewer.SelectionLength);
        if (patch is not { Length: > 0 }
            || !MessageBoxes.Confirm(
                this,
                TranslatedStrings.ConfirmDiscardSelectedLines,
                TranslatedStrings.DiscardSelectedLines,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2))
        {
            return;
        }

        bool staged = item.Staged == StagedStatus.Index;
        RunWorkingTreePatch(module, () => PartialStageWorkflow.ApplyDiscardPatch(module, patch, staged));
    }

    private void StageSelectedLines(bool unstage)
    {
        if (_workingTreeOperationInProgress
            || fileListTabs.SelectedItem != workingTreeTab
            || workingTreePanel.SelectedItem is not { } item
            || !ReferenceEquals(_workingTreeDiffItem, item))
        {
            return;
        }

        IGitModule module = Module;
        if (unstage != PartialStageWorkflow.CanUnstage(item))
        {
            return;
        }

        byte[]? patch = PartialStageWorkflow.CreatePatch(
            module,
            item,
            fileViewer.Text,
            fileViewer.SelectionPosition,
            fileViewer.SelectionLength);
        if (patch is not { Length: > 0 })
        {
            return;
        }

        RunWorkingTreePatch(module, () => PartialStageWorkflow.ApplyPatch(module, patch, unstage));
    }

    private void RunWorkingTreePatch(IGitModule module, Func<ExecutionResult> apply)
    {
        long loadVersion = _repositoryLoadVersion;
        _workingTreeOperationInProgress = true;
        workingTreePanel.SetOperationInProgress(true);

        ThreadHelper.FileAndForget(async () =>
        {
            bool succeeded = false;
            string output;
            try
            {
                ExecutionResult result = apply();
                succeeded = result.ExitedSuccessfully;
                output = result.AllOutput.Trim();
            }
            catch (Exception exception)
            {
                output = exception.ToStringWithData();
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!IsCurrentRepositoryLoad(module, loadVersion))
            {
                return;
            }

            _workingTreeOperationInProgress = false;
            workingTreePanel.SetOperationInProgress(false);
            LoadWorkingTreeStatus(module, loadVersion);

            if (succeeded)
            {
                _workingTreeDiffItem = null;
                fileViewer.ViewPatch(string.Empty);
                workingTreePanel.SetCanStageSelectedLines(false);
                workingTreePanel.SetCanUnstageSelectedLines(false);
                workingTreePanel.SetCanDiscardSelectedLines(false);
                UiCommands.RepoChangedNotifier.Notify();
            }
            else
            {
                string errorMessage = string.IsNullOrWhiteSpace(output) ? TranslatedStrings.Error : output;
                lblStatus.Text = errorMessage;
                MessageBoxes.ShowError(this, errorMessage);
            }
        });
    }

    private static string FormatWorkingTreeStatus(IReadOnlyList<GitItemStatus> status)
    {
        GitItemStatus? error = status.FirstOrDefault(item => item.ErrorMessage is not null);
        if (error is not null)
        {
            throw new InvalidOperationException(error.ErrorMessage);
        }

        GitItemStatus[] items = [.. status.Where(item => !item.IsStatusOnly)];
        int untracked = items.Count(item => item is { IsTracked: false, IsNew: true });

        return items.Length > 0
            ? string.Format(TranslatedStrings.WorkingTreeStatusSummary, items.Length - untracked, untracked)
            : TranslatedStrings.NoResultsFound;
    }

    private void RepoObjectsTree_SelectionChanged(object? sender, EventArgs e)
    {
        if (repoObjectsTree.SelectedRef is { } gitRef)
        {
            RevisionGrid.SelectRevision(gitRef.ObjectId);
        }
        else if (repoObjectsTree.SelectedWorktree?.Sha1 is { } sha1)
        {
            RevisionGrid.SelectRevision(ObjectId.Parse(sha1));
        }
    }

    private void RevisionGrid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_isClosed)
        {
            return;
        }

        GitRevision? selectedRevision = RevisionGrid.SelectedRevision;
        fileStatusList.CanOpenWithDifftool = selectedRevision is { } selected
                                             && ExternalToolWorkflow.ResolveComparison([selected]) is not null;
        fileStatusList.CanResetFileToSelectedRevision = false;
        fileStatusList.CanResetFileToFirstParent = false;
        CancellationToken fileListCancellationToken = _revisionFilesRequestSequence.Next();
        _fileDiffRequestSequence.Next();
        fileStatusList.Clear();
        fileViewer.ViewPatch(string.Empty);
        CommitInfo.Revision = selectedRevision;
        RequestSignatureTabUpdate();
        RefreshRevisionTree();

        if (selectedRevision is not { } revision
            || !revision.HasParent)
        {
            return;
        }

        IGitModule module = Module;
        ObjectId parentId = revision.FirstParentId;
        ThreadHelper.FileAndForget(async () =>
        {
            IReadOnlyList<GitItemStatus> diffs = module.GetDiffFilesWithSubmodulesStatus(
                parentId,
                revision.ObjectId,
                parentId,
                false,
                UntrackedFilesMode.Default,
                fileListCancellationToken);

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(fileListCancellationToken);

            if (!fileListCancellationToken.IsCancellationRequested
                && ReferenceEquals(Module, module)
                && ReferenceEquals(RevisionGrid.SelectedRevision, revision))
            {
                fileStatusList.SetDiffs(diffs);
            }
        });
    }

    private void FileStatusList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        fileStatusList.CanResetFileToSelectedRevision =
            ResetWorkflow.CanResetFileToRevision(RevisionGrid.SelectedRevision, fileStatusList.SelectedItem);
        fileStatusList.CanResetFileToFirstParent =
            ResetWorkflow.CanResetFileToParent(RevisionGrid.SelectedRevision, fileStatusList.SelectedItem);
        if (_isClosed || fileListTabs.SelectedItem != commitFilesTab)
        {
            return;
        }

        if (RevisionGrid.SelectedRevision is not { } revision
            || !revision.HasParent
            || fileStatusList.SelectedItem is not { } item)
        {
            return;
        }

        IGitModule module = Module;
        ObjectId parentId = revision.FirstParentId;
        string extraDiffArguments = fileViewer.ExtraDiffArguments;
        CancellationToken diffCancellationToken = _fileDiffRequestSequence.Next();
        ThreadHelper.FileAndForget(async () =>
        {
            (Patch? patch, string? errorMessage) = await module.GetSingleDiffAsync(
                parentId,
                revision.ObjectId,
                item.Name,
                item.OldName,
                extraDiffArguments,
                module.FilesEncoding,
                true,
                item.IsTracked,
                false,
                GitCommandConfiguration.Default,
                diffCancellationToken);

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(diffCancellationToken);

            if (!diffCancellationToken.IsCancellationRequested
                && ReferenceEquals(Module, module)
                && ReferenceEquals(fileStatusList.SelectedItem, item))
            {
                fileViewer.ViewPatch(patch?.Text ?? errorMessage);
            }
        });
    }

    private async Task CopyPathToClipboardAsync(string path)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (Clipboard is not { } clipboard)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.AboutClipboardUnavailable);
            return;
        }

        await clipboard.SetTextAsync(path);
    }

    private void ShowWorktreeInFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private async Task HandleFilePathActionAsync(FileListAction action)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (fileStatusList.SelectedItem is not { } file)
        {
            return;
        }

        string workingDir = Module.WorkingDir;
        string fullPath = FilePathWorkflow.GetFullPath(workingDir, file.Name);
        switch (action)
        {
            case FileListAction.CopyPath or FileListAction.CopyFullPath:
                if (Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(FilePathWorkflow.FormatPaths([file], workingDir,
                        action == FileListAction.CopyFullPath));
                }

                break;
            case FileListAction.Open:
                if (!File.Exists(fullPath))
                {
                    MessageBoxes.ShowError(this, fullPath);
                    return;
                }

                OpenWithShell(fullPath);
                break;
            case FileListAction.OpenWithDifftool:
                OpenSelectedFileWithDifftool(file);
                break;
            case FileListAction.ResetFileToSelectedRevision:
                ResetSelectedFile(file, false);
                break;
            case FileListAction.ResetFileToFirstParent:
                ResetSelectedFile(file, true);
                break;
            case FileListAction.ShowInFolder:
                string? directory = Path.GetDirectoryName(fullPath);
                if (directory is not null && Directory.Exists(directory))
                {
                    OpenWithShell(directory);
                }

                break;
            case FileListAction.ShowInFileTree:
                if (RevisionGrid.SelectedRevision is { IsArtificial: false } revision)
                {
                    fileListTabs.SelectedItem = revisionTreeTab;
                    revisionFileTree.ShowFile(Module, revision.ObjectId, file.Name);
                }

                break;
        }

        return;

        static void OpenWithShell(string path)
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
    }

    private void OpenSelectedFileWithDifftool(GitItemStatus file)
    {
        if (RevisionGrid.SelectedRevision is not { } revision
            || ExternalToolWorkflow.ResolveComparison([revision]) is not { } comparison)
        {
            return;
        }

        IGitModule module = Module;
        if (ExternalToolWorkflow.GetConfiguredDiffTool(module) is null)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoDiffToolConfiguredError);
            return;
        }

        try
        {
            module.OpenWithDifftool(file.Name, file.OldName, comparison.First, comparison.Second,
                isTracked: file.IsTracked);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private void OpenSelectedFileHistory(bool showBlame)
    {
        if (fileStatusList.SelectedItem is not { } item
            || RevisionGrid.SelectedRevision is not { } revision)
        {
            return;
        }

        FileHistoryWindow window = new(Module, item.Name, revision.ObjectId, showBlame);
        window.Show(this);
    }

    private void WorkingTreePanel_SelectionChanged(object? sender, EventArgs e)
    {
        if (fileListTabs.SelectedItem == workingTreeTab)
        {
            LoadWorkingTreeFileDiff();
        }
    }

    private void FileViewer_SelectionChanged(object? sender, EventArgs e)
    {
        UpdatePartialStageActionState();
    }

    private void FileViewer_DiffOptionsChanged(object? sender, EventArgs e)
    {
        if (fileListTabs.SelectedItem == commitFilesTab)
        {
            FileStatusList_SelectedIndexChanged(sender, e);
        }
    }

    private void FileListTabs_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, fileListTabs))
        {
            return;
        }

        fileViewer.SetDiffOptionsEnabled(fileListTabs.SelectedItem == commitFilesTab);
        _fileDiffRequestSequence.Next();
        fileViewer.ViewPatch(string.Empty);
        if (fileListTabs.SelectedItem == signatureTab)
        {
            LoadCommitSignature();
            return;
        }

        _signatureRequestSequence.Next();
        if (fileListTabs.SelectedItem == workingTreeTab)
        {
            LoadWorkingTreeFileDiff();
        }
        else if (fileListTabs.SelectedItem == commitFilesTab)
        {
            FileStatusList_SelectedIndexChanged(this, EventArgs.Empty);
        }
        else if (fileListTabs.SelectedItem == revisionTreeTab)
        {
            RefreshRevisionTree();
        }
    }

    private void RequestSignatureTabUpdate()
    {
        _signatureRequestSequence.Next();
        long selectionVersion = ++_signatureSelectionVersion;
        lblSignatureStatus.Text = string.Empty;
        txtSignatureDetails.Text = string.Empty;
        Dispatcher.UIThread.Post(() =>
        {
            if (selectionVersion == _signatureSelectionVersion && !_isClosed)
            {
                UpdateSignatureTab();
            }
        });
    }

    private void UpdateSignatureTab()
    {
        bool available = AppSettings.ShowGpgInformation.Value
                         && RevisionGrid.SelectedRevisions.Count == 1
                         && RevisionGrid.SelectedRevision is { ObjectId.IsZeroOrArtificial: false };
        if (!available && fileListTabs.SelectedItem == signatureTab)
        {
            fileListTabs.SelectedItem = commitFilesTab;
        }

        signatureTab.IsVisible = available;
        if (available && fileListTabs.SelectedItem == signatureTab)
        {
            LoadCommitSignature();
        }
    }

    private void LoadCommitSignature()
    {
        CancellationToken cancellationToken = _signatureRequestSequence.Next();
        if (_isClosed || !signatureTab.IsVisible || fileListTabs.SelectedItem != signatureTab
            || RevisionGrid.SelectedRevisions.Count != 1
            || RevisionGrid.SelectedRevision is not { ObjectId.IsZeroOrArtificial: false } revision)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        lblSignatureStatus.Text = TranslatedStrings.LoadingData;
        txtSignatureDetails.Text = string.Empty;
        fileViewer.ViewPatch(string.Empty);
        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                CommitSignatureInfo info =
                    await CommitSignatureWorkflow.LoadAsync(module, revision.ObjectId, cancellationToken);
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
                if (!cancellationToken.IsCancellationRequested && IsCurrentRepositoryLoad(module, loadVersion)
                                                               && fileListTabs.SelectedItem == signatureTab
                                                               && ReferenceEquals(RevisionGrid.SelectedRevision,
                                                                   revision))
                {
                    lblSignatureStatus.Text = info.Status;
                    txtSignatureDetails.Text = info.Details;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!cancellationToken.IsCancellationRequested && IsCurrentRepositoryLoad(module, loadVersion)
                                                               && fileListTabs.SelectedItem == signatureTab
                                                               && ReferenceEquals(RevisionGrid.SelectedRevision,
                                                                   revision))
                {
                    lblSignatureStatus.Text = TranslatedStrings.SignatureVerificationFailed;
                    txtSignatureDetails.Text = exception.ToStringWithData();
                }
            }
        });
    }

    private void RefreshRevisionTree()
    {
        if (fileListTabs.SelectedItem != revisionTreeTab)
        {
            return;
        }

        if (RevisionGrid.SelectedRevision is { IsArtificial: false } revision)
        {
            revisionFileTree.Show(Module, revision.ObjectId);
        }
        else
        {
            revisionFileTree.Clear();
        }

        fileViewer.ViewPatch(string.Empty);
    }

    private void ShowRevisionTreeFile()
    {
        if (_isClosed || fileListTabs.SelectedItem != revisionTreeTab)
        {
            return;
        }

        CancellationToken cancellationToken = _fileDiffRequestSequence.Next();
        fileViewer.ViewPatch(string.Empty);
        if (revisionFileTree.SelectedFile is not { } entry)
        {
            return;
        }

        IGitModule module = Module;
        ThreadHelper.FileAndForget(async () =>
        {
            Bitmap? image = null;
            try
            {
                string? text = null;
                if (FileHelper.IsImage(entry.Path))
                {
                    using MemoryStream? stream =
                        await module.GetFileStreamAsync(entry.ObjectId.ToString(), cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();
                    if (stream is null)
                    {
                        throw new IOException("Git could not load the image blob.");
                    }

                    image = await Task.Run(() => new Bitmap(stream), cancellationToken);
                }
                else
                {
                    text = await Task.Run(() => module.GetFileText(entry.ObjectId, module.FilesEncoding, false),
                        cancellationToken);
                }

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
                if (!cancellationToken.IsCancellationRequested && !_isClosed && ReferenceEquals(Module, module)
                    && fileListTabs.SelectedItem == revisionTreeTab &&
                    ReferenceEquals(revisionFileTree.SelectedFile, entry))
                {
                    if (image is not null)
                    {
                        fileViewer.ViewImage(image);
                        image = null;
                    }
                    else
                    {
                        fileViewer.ViewPatch(text ?? string.Empty);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (!cancellationToken.IsCancellationRequested && !_isClosed && ReferenceEquals(Module, module)
                    && fileListTabs.SelectedItem == revisionTreeTab &&
                    ReferenceEquals(revisionFileTree.SelectedFile, entry))
                {
                    fileViewer.ViewPatch(string.Format(TranslatedStrings.FilePreviewFailed, exception.Message));
                }
            }
            finally
            {
                image?.Dispose();
            }
        });
    }

    private void OpenRevisionTreeFileHistory(bool showBlame)
    {
        if (revisionFileTree.SelectedFile is { } entry)
        {
            new FileHistoryWindow(Module, entry.Path, revisionFileTree.Revision, showBlame).Show(this);
        }
    }

    private void LoadWorkingTreeFileDiff()
    {
        if (_isClosed)
        {
            return;
        }

        _fileDiffRequestSequence.Next();
        if (workingTreePanel.SelectedItem is not { } item)
        {
            _workingTreeDiffItem = null;
            fileViewer.ViewPatch(string.Empty);
            workingTreePanel.SetCanStageSelectedLines(false);
            workingTreePanel.SetCanUnstageSelectedLines(false);
            workingTreePanel.SetCanDiscardSelectedLines(false);
            return;
        }

        _workingTreeDiffItem = null;
        fileViewer.ViewPatch(string.Empty);
        workingTreePanel.SetCanStageSelectedLines(false);
        workingTreePanel.SetCanUnstageSelectedLines(false);
        workingTreePanel.SetCanDiscardSelectedLines(false);
        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        CancellationToken cancellationToken = _workingTreeDiffRequestSequence.Next();
        ThreadHelper.FileAndForget(async () =>
        {
            ObjectId firstId = item.Staged == StagedStatus.Index ? module.GetCurrentCheckout() : ObjectId.IndexId;
            ObjectId secondId = item.Staged == StagedStatus.Index ? ObjectId.IndexId : ObjectId.WorkTreeId;
            (Patch? patch, string? errorMessage) = await module.GetSingleDiffAsync(
                firstId,
                secondId,
                item.Name,
                item.OldName,
                "",
                module.FilesEncoding,
                false,
                item.IsTracked,
                false,
                GitCommandConfiguration.Default,
                cancellationToken);

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (!cancellationToken.IsCancellationRequested
                && IsCurrentRepositoryLoad(module, loadVersion)
                && fileListTabs.SelectedItem == workingTreeTab
                && ReferenceEquals(workingTreePanel.SelectedItem, item))
            {
                fileViewer.ViewPatch(patch?.Text ?? errorMessage);
                _workingTreeDiffItem = patch is null ? null : item;
                UpdatePartialStageActionState();
            }
        });
    }

    private void UpdatePartialStageActionState()
    {
        GitItemStatus? item = _workingTreeDiffItem;
        bool hasLineSelection = fileListTabs.SelectedItem == workingTreeTab
                                && item is not null
                                && ReferenceEquals(item, workingTreePanel.SelectedItem)
                                && (PartialStageWorkflow.CanStage(item) || PartialStageWorkflow.CanUnstage(item))
                                && fileViewer.SelectionLength > 0
                                && PartialStageWorkflow.CreatePatch(
                                    Module,
                                    item,
                                    fileViewer.Text,
                                    fileViewer.SelectionPosition,
                                    fileViewer.SelectionLength) is { Length: > 0 };

        workingTreePanel.SetCanStageSelectedLines(hasLineSelection && PartialStageWorkflow.CanStage(item));
        workingTreePanel.SetCanUnstageSelectedLines(hasLineSelection && PartialStageWorkflow.CanUnstage(item));
        workingTreePanel.SetCanDiscardSelectedLines(hasLineSelection);
    }

    private void UICommands_PostRepositoryChanged(object? sender, GitUiEventArgs e)
    {
        this.InvokeAndForget(ReloadRepository);
    }

    private void FormBrowse_Closed(object? sender, EventArgs e)
    {
        _isClosed = true;
        if (PluginRegistry.IsInitialized)
        {
            PluginRegistry.Unregister(UiCommands, this);
        }

        UiCommands.PostRepositoryChanged -= UICommands_PostRepositoryChanged;
        RevisionGrid.SelectionChanged -= RevisionGrid_SelectionChanged;
        fileStatusList.SelectedIndexChanged -= FileStatusList_SelectedIndexChanged;
        workingTreePanel.SelectionChanged -= WorkingTreePanel_SelectionChanged;
        fileViewer.SelectionChanged -= FileViewer_SelectionChanged;
        fileViewer.DiffOptionsChanged -= FileViewer_DiffOptionsChanged;
        fileViewer.ViewPatch(string.Empty);
        fileListTabs.SelectionChanged -= FileListTabs_SelectionChanged;
        repoObjectsTree.SelectionChanged -= RepoObjectsTree_SelectionChanged;
        Interlocked.Increment(ref _repositoryLoadVersion);
        _repositoryDataRequestSequence.Dispose();
        _revisionFilesRequestSequence.Dispose();
        _signatureRequestSequence.Dispose();
        _fileDiffRequestSequence.Dispose();
        _workingTreeStatusRequestSequence.Dispose();
        _workingTreeDiffRequestSequence.Dispose();
        _recentRepositoriesRequestSequence.Dispose();
    }

    private void OpenToolStripMenuItemClick(object? sender, EventArgs e)
    {
        using FolderBrowserDialog dialog = new()
        {
            SelectedPath = string.IsNullOrWhiteSpace(Module.WorkingDir) ? null : Module.WorkingDir
        };
        if (dialog.ShowDialog(this) is DialogResult.Ok && dialog.SelectedPath is { } path)
        {
            OpenRepository(path);
        }
    }

    private void RefreshToolStripMenuItemClick(object? sender, EventArgs e)
    {
        UiCommands.RepoChangedNotifier.Notify();
    }

    private async Task ShowSparseCheckoutAsync()
    {
        SparseCheckoutWindow dialog = new(UiCommands);
        await dialog.ShowDialog<bool>(this);
    }

    private async Task ManageRemotesAsync()
    {
        RemoteManagementWindow dialog = new(Module);
        await dialog.ShowDialog<bool>(this);
        if (dialog.HasChanges)
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task ManageSubmodulesAsync()
    {
        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        SubmoduleManagementWindow dialog = new(module, UiCommands, OpenRepository);
        await dialog.ShowDialog<bool>(this);
        if (dialog.HasChanges && IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task InitializeRepositoryAsync()
    {
        InitRepositoryWindow dialog = new(
            UiCommands.GetRequiredService<IGitExecutorProvider>(),
            OpenRepository,
            Module.WorkingDir);
        await dialog.ShowDialog<bool>(this);
    }

    private async Task CloneRepositoryAsync()
    {
        CloneRepositoryWindow dialog = new(UiCommands, null, path => OpenRepository(path));
        await dialog.ShowDialog<bool>(this);
    }

    private async Task ShowReflogAsync()
    {
        ReflogWindow dialog = new(Module);
        await dialog.ShowDialog<bool>(this);
        if (dialog.RequestedCommand is { } command)
        {
            RunRemoteCommand(command);
        }
    }

    private async Task ApplyPatchAsync()
    {
        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false, Title = TranslatedStrings.ApplyPatchMenu
        });

        if (files.Count == 0)
        {
            return;
        }

        IGitModule module = Module;
        long loadVersion = _repositoryLoadVersion;
        ArgumentString arguments;
        try
        {
            string patchPath = files[0].Path.LocalPath;
            PatchOptionsWindow optionsDialog = new(!PatchWorkflow.IsDiffPatch(patchPath));
            PatchApplyOptions? patchOptions = await optionsDialog.ShowDialog<PatchApplyOptions?>(this);
            if (patchOptions is null)
            {
                return;
            }

            arguments = PatchWorkflow.BuildApply(module, patchPath, patchOptions);
        }
        catch (IOException)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.PatchFileReadError);
            return;
        }
        catch (UnauthorizedAccessException)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.PatchFileReadError);
            return;
        }

        UiCommands.StartGitCommandProcessDialog(this, arguments);
        if (IsCurrentRepositoryLoad(module, loadVersion))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private async Task FormatPatchAsync()
    {
        IGitModule module = Module;
        long repositoryLoadVersion = _repositoryLoadVersion;
        IReadOnlyList<GitRevision> revisions = [.. RevisionGrid.SelectedRevisions.Reverse()];
        if (revisions.Count == 0 || revisions.Any(revision => revision.ObjectId.IsArtificial))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.NoRevision);
            return;
        }

        string previousOutputDirectory = AppSettings.LastFormatPatchDir;
        IStorageFolder? suggestedStartLocation = Directory.Exists(previousOutputDirectory)
            ? await StorageProvider.TryGetFolderFromPathAsync(previousOutputDirectory)
            : null;
        IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            SuggestedStartLocation = suggestedStartLocation,
            Title = TranslatedStrings.FormatPatchMenu
        });

        if (folders.Count == 0)
        {
            return;
        }

        if (folders[0].TryGetLocalPath() is not { } outputDirectory)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.ChooseDirectory);
            return;
        }

        if (!Directory.Exists(outputDirectory))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.ChooseDirectory);
            return;
        }

        if (!IsCurrentRepositoryLoad(module, repositoryLoadVersion))
        {
            return;
        }

        try
        {
            AppSettings.LastFormatPatchDir = outputDirectory;
            IReadOnlyList<ArgumentString> commands =
                PatchWorkflow.BuildFormatPatches(module, revisions, outputDirectory);
            string result = await Task.Run(() => string.Join(
                Environment.NewLine,
                commands.Select(command => module.GitExecutable.GetOutput(command))));

            if (string.IsNullOrWhiteSpace(result))
            {
                MessageBoxes.ShowError(this, TranslatedStrings.NoResultsFound);
                return;
            }

            MessageBoxes.Show(this, result, TranslatedStrings.FormatPatchMenu, MessageBoxButtons.Ok,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBoxes.ShowError(this, exception.ToStringWithData());
        }
    }

    private async Task ViewPatchAsync()
    {
        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false, Title = TranslatedStrings.ViewPatchMenu
        });

        if (files.Count == 0)
        {
            return;
        }

        try
        {
            string patch = await Task.Run(() => PatchWorkflow.ReadPatchFile(files[0].Path.LocalPath));
            fileViewer.ViewPatch(patch);
        }
        catch (IOException)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.PatchFileReadError);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBoxes.ShowError(this, TranslatedStrings.PatchFileReadError);
        }
    }

    private void fetchAllToolStripMenuItem_Click(object? sender, EventArgs e)
    {
        ArgumentString arguments = new GitArgumentBuilder("fetch") { "--all", "--progress" };

        if (UiCommands.StartGitCommandProcessDialog(this, arguments))
        {
            UiCommands.RepoChangedNotifier.Notify();
        }
    }

    private void SetTheme(ThemeId themeId)
    {
        AppSettings.ThemeId = themeId;
        ThemePreference.Apply(themeId);
        UpdateThemeMenu();
    }

    private void UpdateThemeMenu()
    {
        ThemeId themeId = AppSettings.ThemeId;
        bool followsSystem = themeId == ThemeId.WindowsAppColorModeId;
        bool isDark = themeId == ThemeId.DefaultDark;
        systemThemeMenuItem.IsChecked = followsSystem;
        darkThemeMenuItem.IsChecked = isDark;
        lightThemeMenuItem.IsChecked = !followsSystem && !isDark;
    }

    private enum RepositoryOperation
    {
        None,
        Unknown,
        Merge,
        Rebase,
        Patch,
        CherryPick,
        Revert,
        Bisect
    }

    private readonly record struct RepositoryOperationState(RepositoryOperation Operation, bool HasUnresolvedConflicts)
    {
        public bool IsActive
        {
            get => Operation != RepositoryOperation.None || HasUnresolvedConflicts;
        }
    }
}
