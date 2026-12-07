using Avalonia.Controls;
using GitCommands;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Plugins;
using GitExtensions.Extensibility.Settings;
using GitExtensions.Shims.WinForms;
using GitUI.CommandsDialogs;
using GitUI.HelperDialogs;
using Image = GitExtensions.Shims.WinForms.Image;

namespace GitUI;

// Twin of GitUI/GitUICommands.cs. Members are implemented as their dialogs get ported;
// everything else throws NotImplementedException naming the member, so a missing port
// surfaces clearly instead of failing silently.

/// <summary>Contains methods to invoke Git Extensions forms, dialogs, etc.</summary>
public sealed class GitUiCommands : IGitUiCommands
{
    private readonly CommitTemplateManager _commitTemplateManager;
    private readonly IServiceProvider _serviceProvider;

    public GitUiCommands(IServiceProvider serviceProvider, IGitModule module)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(module);

        _serviceProvider = serviceProvider;
        Module = module;
        _commitTemplateManager = new CommitTemplateManager(() => Module);

        RepoChangedNotifier = new ActionNotifier(() => InvokeEvent(null, PostRepositoryChanged));
    }

    public IGitModule Module { get; }

    public IGitModule Module
    {
        get => Module;
    }

    public ILockableNotifier RepoChangedNotifier { get; }
    public IBrowseRepo? BrowseRepo { get; set; }

    public object? GetService(Type serviceType)
    {
        return _serviceProvider.GetService(serviceType);
    }

    public IGitUiCommands WithGitModule(IGitModule module)
    {
        return new GitUiCommands(_serviceProvider, module);
    }

    public IGitUiCommands WithWorkingDirectory(string? workingDirectory)
    {
        return new GitUiCommands(_serviceProvider,
            new GitModule(this.GetRequiredService<IGitExecutorProvider>(), workingDirectory));
    }

    public void AddCommitTemplate(string key, Func<string> addingText, Image? icon, bool isRegex = false)
    {
        _commitTemplateManager.Register(key, addingText, icon, isRegex);
    }

    public void RemoveCommitTemplate(string key)
    {
        _commitTemplateManager.Unregister(key);
    }

    public bool StartCommandLineProcessDialog(IWin32Window? owner, IGitCommand command)
    {
        // TODO(avalonia-port): use FormRemoteProcess for remote commands once it is ported.
        bool success = FormProcess.ShowDialog(owner, this, command.Arguments, Module.WorkingDir, null, true);

        if (success && command.ChangesRepoState)
        {
            RepoChangedNotifier.Notify();
        }

        return success;
    }

    public bool StartCommandLineProcessDialog(IWin32Window? owner, string? command, ArgumentString arguments)
    {
        return FormProcess.ShowDialog(owner, this, arguments, Module.WorkingDir, null, true, command);
    }

    public bool StartGitCommandProcessDialog(IWin32Window? owner, ArgumentString arguments)
    {
        return FormProcess.ShowDialog(owner, this, arguments, Module.WorkingDir, null, true);
    }

    public bool StashApply(IWin32Window? owner, string stashName)
    {
        return RunStashCommand(owner, new GitArgumentBuilder("stash") { "apply", stashName.Quote() });
    }

    public bool StashDrop(IWin32Window? owner, string stashName)
    {
        return RunStashCommand(owner, new GitArgumentBuilder("stash") { "drop", stashName.Quote() });
    }

    public bool StashPop(IWin32Window? owner, string stashName = "")
    {
        return RunStashCommand(owner, new GitArgumentBuilder("stash") { "pop", stashName.QuoteNe() });
    }

    public bool StashSave(IWin32Window? owner, bool includeUntrackedFiles, bool keepIndex = false,
        string message = "", IReadOnlyList<string>? selectedFiles = null)
    {
        return RunStashCommand(owner, Commands.StashSave(includeUntrackedFiles, keepIndex, message, selectedFiles));
    }

    private bool RunStashCommand(IWin32Window? owner, ArgumentString arguments)
    {
        FormProcess.ShowDialog(owner, this, arguments, Module.WorkingDir, null, true);

        // git-stash may have changed commits also if aborted, the grid must be refreshed
        RepoChangedNotifier.Notify();
        return true;
    }

    private void InvokeEvent(IWin32Window? ownerForm, EventHandler<GitUiEventArgs>? gitUiEventHandler)
    {
        try
        {
            gitUiEventHandler?.Invoke(this, new GitUiEventArgs(ownerForm, this));
        }
        catch (Exception ex)
        {
            MessageBoxes.ShowError(ownerForm, $"{ex.Message}{Environment.NewLine}{ex.StackTrace}");
        }
    }

    private static NotImplementedException NotPorted(string member)
    {
        return new NotImplementedException($"{member} is not ported to the Avalonia UI yet.");
    }

    #region Events

    // Raised like WinForms as the corresponding actions get ported.
#pragma warning disable CS0067 // The event is never used
    public event EventHandler<GitUiEventArgs>? PreCheckoutRevision;

    public event EventHandler<GitUiEventArgs>? PreCheckoutRevision
    {
        add => PreCheckoutRevision += value;
        remove => PreCheckoutRevision -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostCheckoutRevision;

    public event EventHandler<GitUiPostActionEventArgs>? PostCheckoutRevision
    {
        add => PostCheckoutRevision += value;
        remove => PostCheckoutRevision -= value;
    }

    public event EventHandler<GitUiEventArgs>? PreCheckoutBranch;

    public event EventHandler<GitUiEventArgs>? PreCheckoutBranch
    {
        add => PreCheckoutBranch += value;
        remove => PreCheckoutBranch -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostCheckoutBranch;

    public event EventHandler<GitUiPostActionEventArgs>? PostCheckoutBranch
    {
        add => PostCheckoutBranch += value;
        remove => PostCheckoutBranch -= value;
    }

    public event EventHandler<GitUiEventArgs>? PreCommit;

    public event EventHandler<GitUiEventArgs>? PreCommit
    {
        add => PreCommit += value;
        remove => PreCommit -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostCommit;

    public event EventHandler<GitUiPostActionEventArgs>? PostCommit
    {
        add => PostCommit += value;
        remove => PostCommit -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostEditGitIgnore;

    public event EventHandler<GitUiPostActionEventArgs>? PostEditGitIgnore
    {
        add => PostEditGitIgnore += value;
        remove => PostEditGitIgnore -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostSettings;

    public event EventHandler<GitUiPostActionEventArgs>? PostSettings
    {
        add => PostSettings += value;
        remove => PostSettings -= value;
    }

    public event EventHandler<GitUiPostActionEventArgs>? PostUpdateSubmodules;

    public event EventHandler<GitUiPostActionEventArgs>? PostUpdateSubmodules
    {
        add => PostUpdateSubmodules += value;
        remove => PostUpdateSubmodules -= value;
    }

    public event EventHandler<GitUiEventArgs>? PostBrowseInitialize;

    public event EventHandler<GitUiEventArgs>? PostBrowseInitialize
    {
        add => PostBrowseInitialize += value;
        remove => PostBrowseInitialize -= value;
    }

    /// <summary>
    ///     listeners for changes being made to repository
    /// </summary>
    public event EventHandler<GitUiEventArgs>? PostRepositoryChanged;

    /// <summary>
    ///     listeners for changes being made to repository
    /// </summary>
    public event EventHandler<GitUiEventArgs>? PostRepositoryChanged
    {
        add => PostRepositoryChanged += value;
        remove => PostRepositoryChanged -= value;
    }

    public event EventHandler<GitUiEventArgs>? PostRegisterPlugin;
    public event EventHandler<GitUiEventArgs>? PostRegisterPlugin
    {
        add => PostRegisterPlugin += value;
        remove => PostRegisterPlugin -= value;
    }
#pragma warning restore CS0067

    #endregion

    #region Not ported yet

    public void AddUpstreamRemote(IWin32Window? owner, IRepositoryHostPlugin gitHoster)
    {
        throw NotPorted(nameof(AddUpstreamRemote));
    }

    public IGitRemoteCommand CreateRemoteCommand()
    {
        throw NotPorted(nameof(CreateRemoteCommand));
    }

    public bool DoActionOnRepo(Func<bool> action)
    {
        throw NotPorted(nameof(DoActionOnRepo));
    }

    public void OpenWithDifftool(IWin32Window? owner, IReadOnlyList<GitRevision?> revisions, string fileName,
        string? oldFileName, RevisionDiffKind diffKind, bool isTracked, string? customTool = null)
    {
        throw NotPorted(nameof(OpenWithDifftool));
    }

    public void RaisePostBrowseInitialize(IWin32Window? owner)
    {
        InvokeEvent(owner, PostBrowseInitialize);
    }

    public void RaisePostRegisterPlugin(IWin32Window? owner)
    {
        InvokeEvent(owner, PostRegisterPlugin);
    }

    public bool RunCommand(IReadOnlyList<string> args)
    {
        throw NotPorted(nameof(RunCommand));
    }

    public void ShowModelessForm(IWin32Window? owner, bool requiresValidWorkingDir,
        EventHandler<GitUiEventArgs>? preEvent, EventHandler<GitUiPostActionEventArgs>? postEvent,
        Func<Form> provideForm)
    {
        throw NotPorted(nameof(ShowModelessForm));
    }

    public bool StartAddFilesDialog(IWin32Window? owner, string? addFiles = null)
    {
        AddFilesWindow dialog = new(this, addFiles);
        switch (owner)
        {
            case Window ownerWindow:
                return ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog<bool>(ownerWindow));
            case null:
                dialog.Show();
                return true;
            default:
                throw new ArgumentException("The add files dialog owner must be an Avalonia window.", nameof(owner));
        }
    }

    public bool StartAddToGitIgnoreDialog(IWin32Window? owner, bool localExclude, params string[] filePattern)
    {
        throw NotPorted(nameof(StartAddToGitIgnoreDialog));
    }

    public bool StartAmendCommitDialog(IWin32Window? owner, GitRevision revision)
    {
        throw NotPorted(nameof(StartAmendCommitDialog));
    }

    public bool StartApplyPatchDialog(IWin32Window? owner, string? patchFile = null)
    {
        throw NotPorted(nameof(StartApplyPatchDialog));
    }

    public bool StartArchiveDialog(IWin32Window? owner = null, GitRevision? revision = null,
        GitRevision? revision2 = null, string? path = null)
    {
        if (revision is null)
        {
            return false;
        }

        ArchiveWindow dialog = new(this, revision, revision2, path);
        switch (owner)
        {
            case Window ownerWindow:
                return ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog<bool>(ownerWindow));
            case null:
                dialog.Show();
                return true;
            default:
                throw new ArgumentException("The archive dialog owner must be an Avalonia window.", nameof(owner));
        }
    }

    public void StartBatchFileProcessDialog(string batchFile)
    {
        throw NotPorted(nameof(StartBatchFileProcessDialog));
    }

    public bool StartBrowseDialog(IWin32Window? owner, BrowseArguments? args = null)
    {
        throw NotPorted(nameof(StartBrowseDialog));
    }

    public bool StartCheckoutBranch(IWin32Window? owner, IReadOnlyList<ObjectId>? containObjectIds)
    {
        throw NotPorted(nameof(StartCheckoutBranch));
    }

    public bool StartCheckoutBranch(IWin32Window? owner, string branch = "", bool remote = false,
        IReadOnlyList<ObjectId>? containObjectIds = null)
    {
        throw NotPorted(nameof(StartCheckoutBranch));
    }

    public bool StartCheckoutRemoteBranch(IWin32Window? owner, string branch)
    {
        throw NotPorted(nameof(StartCheckoutRemoteBranch));
    }

    public bool StartCheckoutRevisionDialog(IWin32Window? owner, string? revision = null)
    {
        throw NotPorted(nameof(StartCheckoutRevisionDialog));
    }

    public bool StartCherryPickDialog(IWin32Window? owner = null, GitRevision? revision = null)
    {
        throw NotPorted(nameof(StartCherryPickDialog));
    }

    public bool StartCherryPickDialog(IWin32Window? owner, IEnumerable<GitRevision> revisions)
    {
        throw NotPorted(nameof(StartCherryPickDialog));
    }

    public bool StartCleanupRepositoryDialog(IWin32Window? owner = null, string? path = null)
    {
        CleanupRepositoryWindow dialog = new(this, path);
        switch (owner)
        {
            case Window ownerWindow:
                return ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog<bool>(ownerWindow));
            case null:
                dialog.Show();
                return true;
            default:
                throw new ArgumentException("The cleanup dialog owner must be an Avalonia window.", nameof(owner));
        }
    }

    public bool StartCloneDialog(IWin32Window? owner, string url,
        EventHandler<GitModuleEventArgs> gitModuleChanged)
    {
        return StartCloneDialog(owner, url, openedFromProtocolHandler: false, gitModuleChanged);
    }

    public bool StartCloneDialog(IWin32Window? owner, string? url = null,
        bool openedFromProtocolHandler = false, EventHandler<GitModuleEventArgs>? gitModuleChanged = null)
    {
        CloneRepositoryWindow dialog = new(
            this,
            url,
            path => gitModuleChanged?.Invoke(
                this,
                new GitModuleEventArgs(new GitModule(this.GetRequiredService<IGitExecutorProvider>(), path))));
        switch (owner)
        {
            case Window ownerWindow:
                return ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog<bool>(ownerWindow));
            case null:
                dialog.Show();
                return true;
            default:
                throw new ArgumentException("The clone dialog owner must be an Avalonia window.", nameof(owner));
        }
    }

    public void StartCloneForkFromHoster(IWin32Window? owner, IRepositoryHostPlugin gitHoster,
        EventHandler<GitModuleEventArgs>? gitModuleChanged)
    {
        throw NotPorted(nameof(StartCloneForkFromHoster));
    }

    public bool StartCommitDialog(IWin32Window? owner, string? commitMessage = null,
        bool showOnlyWhenChanges = false)
    {
        throw NotPorted(nameof(StartCommitDialog));
    }

    public bool StartCompareRevisionsDialog(IWin32Window? owner = null)
    {
        throw NotPorted(nameof(StartCompareRevisionsDialog));
    }

    public bool StartCreateBranchDialog(IWin32Window? owner = null, ObjectId objectId = default,
        string? newBranchNamePrefix = null)
    {
        throw NotPorted(nameof(StartCreateBranchDialog));
    }

    public bool StartCreateBranchDialog(IWin32Window? owner, string? branch)
    {
        throw NotPorted(nameof(StartCreateBranchDialog));
    }

    public void StartCreatePullRequest(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartCreatePullRequest));
    }

    public void StartCreatePullRequest(IWin32Window? owner, IRepositoryHostPlugin gitHoster,
        string? chooseRemote = null, string? chooseBranch = null)
    {
        throw NotPorted(nameof(StartCreatePullRequest));
    }

    public bool StartCreateTagDialog(IWin32Window? owner = null, GitRevision? revision = null)
    {
        throw NotPorted(nameof(StartCreateTagDialog));
    }

    public bool StartDeleteBranchDialog(IWin32Window? owner, IEnumerable<string> branches)
    {
        throw NotPorted(nameof(StartDeleteBranchDialog));
    }

    public bool StartDeleteBranchDialog(IWin32Window? owner, string branch)
    {
        throw NotPorted(nameof(StartDeleteBranchDialog));
    }

    public bool StartDeleteRemoteBranchDialog(IWin32Window? owner, string remoteBranch)
    {
        throw NotPorted(nameof(StartDeleteRemoteBranchDialog));
    }

    public bool StartDeleteTagDialog(IWin32Window? owner, string? tag)
    {
        throw NotPorted(nameof(StartDeleteTagDialog));
    }

    public bool StartEditGitAttributesDialog(IWin32Window? owner = null)
    {
        throw NotPorted(nameof(StartEditGitAttributesDialog));
    }

    public bool StartEditGitIgnoreDialog(IWin32Window? owner, bool localExcludes)
    {
        throw NotPorted(nameof(StartEditGitIgnoreDialog));
    }

    public bool StartFileEditorDialog(string? filename, bool showWarning = false, int? lineNumber = null)
    {
        throw NotPorted(nameof(StartFileEditorDialog));
    }

    public void StartFileHistoryDialog(IWin32Window? owner, string fileName, GitRevision? revision = null,
        bool filterByRevision = false, bool showBlame = false)
    {
        throw NotPorted(nameof(StartFileHistoryDialog));
    }

    public bool StartFixupCommitDialog(IWin32Window? owner, GitRevision revision)
    {
        throw NotPorted(nameof(StartFixupCommitDialog));
    }

    public bool StartFormCommitDiff(ObjectId objectId)
    {
        throw NotPorted(nameof(StartFormCommitDiff));
    }

    public bool StartFormatPatchDialog(IWin32Window? owner = null)
    {
        throw NotPorted(nameof(StartFormatPatchDialog));
    }

    public bool StartGeneralSettingsDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartGeneralSettingsDialog));
    }

    public bool StartInitializeDialog(IWin32Window? owner = null, string? dir = null,
        EventHandler<GitModuleEventArgs>? gitModuleChanged = null)
    {
        throw NotPorted(nameof(StartInitializeDialog));
    }

    public bool StartInteractiveRebase(IWin32Window? owner, string onto)
    {
        throw NotPorted(nameof(StartInteractiveRebase));
    }

    public bool StartMailMapDialog(IWin32Window? owner = null)
    {
        throw NotPorted(nameof(StartMailMapDialog));
    }

    public bool StartMergeBranchDialog(IWin32Window? owner, string? branch)
    {
        throw NotPorted(nameof(StartMergeBranchDialog));
    }

    public bool StartPluginSettingsDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartPluginSettingsDialog));
    }

    public bool StartPullDialog(IWin32Window? owner = null, string? remoteBranch = null, string? remote = null,
        GitPullAction pullAction = GitPullAction.None)
    {
        throw NotPorted(nameof(StartPullDialog));
    }

    public bool StartPullDialogAndPullImmediately(IWin32Window? owner = null, string? remoteBranch = null,
        string? remote = null, GitPullAction pullAction = GitPullAction.None)
    {
        throw NotPorted(nameof(StartPullDialogAndPullImmediately));
    }

    public bool StartPullDialogAndPullImmediately(out bool pullCompleted, IWin32Window? owner = null,
        string? remoteBranch = null, string? remote = null, GitPullAction pullAction = GitPullAction.None)
    {
        throw NotPorted(nameof(StartPullDialogAndPullImmediately));
    }

    public void StartPullRequestsDialog(IWin32Window? owner, IRepositoryHostPlugin gitHoster)
    {
        throw NotPorted(nameof(StartPullRequestsDialog));
    }

    public bool StartPushDialog(IWin32Window? owner, bool pushOnShow)
    {
        throw NotPorted(nameof(StartPushDialog));
    }

    public bool StartPushDialog(IWin32Window? owner, bool pushOnShow, bool forceWithLease,
        out bool pushCompleted, string? branchName = null)
    {
        throw NotPorted(nameof(StartPushDialog));
    }

    public bool StartRebase(IWin32Window? owner, string onto)
    {
        throw NotPorted(nameof(StartRebase));
    }

    public bool StartRebaseDialog(IWin32Window? owner, string? from, string? to, string? onto,
        bool interactive = false, bool startRebaseImmediately = true)
    {
        throw NotPorted(nameof(StartRebaseDialog));
    }

    public bool StartRebaseDialog(IWin32Window? owner, string? onto)
    {
        throw NotPorted(nameof(StartRebaseDialog));
    }

    public bool StartRebaseDialogWithAdvOptions(IWin32Window? owner, string onto, string from = "")
    {
        throw NotPorted(nameof(StartRebaseDialogWithAdvOptions));
    }

    public bool StartRemotesDialog(IWin32Window? owner, string? preselectRemote = null,
        string? preselectLocal = null)
    {
        throw NotPorted(nameof(StartRemotesDialog));
    }

    public bool StartRenameDialog(IWin32Window? owner, string branch)
    {
        throw NotPorted(nameof(StartRenameDialog));
    }

    public bool StartRepoSettingsDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartRepoSettingsDialog));
    }

    public bool StartResetChangesDialog(IWin32Window? owner, IReadOnlyCollection<GitItemStatus> workTreeFiles,
        bool onlyWorkTree)
    {
        throw NotPorted(nameof(StartResetChangesDialog));
    }

    public bool StartResetCurrentBranchDialog(IWin32Window? owner, string branch)
    {
        throw NotPorted(nameof(StartResetCurrentBranchDialog));
    }

    public bool StartResolveConflictsDialog(IWin32Window? owner = null, bool offerCommit = true)
    {
        ConflictResolutionWindow dialog = new(Module, offerCommit);
        switch (owner)
        {
            case Window ownerWindow:
                {
                    ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog(ownerWindow));
                    if (dialog.ContinueRequested && ConflictWorkflow.BuildContinue(Module) is { } continueCommand)
                    {
                        StartGitCommandProcessDialog(owner, continueCommand);
                    }

                    break;
                }
            case null:
                dialog.Show();
                break;
            default:
                throw new ArgumentException("The conflict dialog owner must be an Avalonia window.", nameof(owner));
        }

        return true;
    }

    public bool StartRevertCommitDialog(IWin32Window? owner, GitRevision revision)
    {
        throw NotPorted(nameof(StartRevertCommitDialog));
    }

    public bool StartSettingsDialog(IGitPlugin gitPlugin)
    {
        throw NotPorted(nameof(StartSettingsDialog));
    }

    public bool StartSettingsDialog(IWin32Window? owner, SettingsPageReference? initialPage = null)
    {
        throw NotPorted(nameof(StartSettingsDialog));
    }

    public bool StartSettingsDialog(Type pageType)
    {
        throw NotPorted(nameof(StartSettingsDialog));
    }

    public bool StartSparseWorkingCopyDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartSparseWorkingCopyDialog));
    }

    public bool StartSquashCommitDialog(IWin32Window? owner, GitRevision revision)
    {
        throw NotPorted(nameof(StartSquashCommitDialog));
    }

    public bool StartStashDialog(IWin32Window? owner = null, bool manageStashes = true,
        string? initialStash = null)
    {
        throw NotPorted(nameof(StartStashDialog));
    }

    public bool StartSubmodulesDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartSubmodulesDialog));
    }

    public bool StartSyncSubmodulesDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartSyncSubmodulesDialog));
    }

    public bool StartTheContinueRebaseDialog(IWin32Window? owner)
    {
        throw NotPorted(nameof(StartTheContinueRebaseDialog));
    }

    public bool StartUpdateSubmoduleDialog(IWin32Window? owner, string submoduleLocalPath,
        string submoduleParentPath)
    {
        throw NotPorted(nameof(StartUpdateSubmoduleDialog));
    }

    public bool StartUpdateSubmodulesDialog(IWin32Window? owner, string submoduleLocalPath = "")
    {
        throw NotPorted(nameof(StartUpdateSubmodulesDialog));
    }

    public bool StartVerifyDatabaseDialog(IWin32Window? owner = null)
    {
        VerifyRepositoryWindow dialog = new(this);
        switch (owner)
        {
            case Window ownerWindow:
                return ThreadHelper.JoinableTaskFactory.Run(async () => await dialog.ShowDialog<bool>(ownerWindow));
            case null:
                dialog.Show();
                return true;
            default:
                throw new ArgumentException("The verify dialog owner must be an Avalonia window.", nameof(owner));
        }
    }

    public bool StartViewPatchDialog(IWin32Window? owner, string? patchFile = null)
    {
        throw NotPorted(nameof(StartViewPatchDialog));
    }

    public bool StartViewPatchDialog(string patchFile)
    {
        throw NotPorted(nameof(StartViewPatchDialog));
    }

    public bool StashStaged(IWin32Window? owner)
    {
        throw NotPorted(nameof(StashStaged));
    }

    public void UpdateSubmodules(IWin32Window? owner)
    {
        throw NotPorted(nameof(UpdateSubmodules));
    }

    public bool WorktreeCreate(IWin32Window? owner, string mainWorktreePath)
    {
        throw NotPorted(nameof(WorktreeCreate));
    }

    public bool WorktreeDelete(IWin32Window? owner, string worktreePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(worktreePath);
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        string targetPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(worktreePath));
        GitWorktree? worktree = Module.GetWorktrees().FirstOrDefault(candidate =>
            string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate.Path)), targetPath, comparison));
        if (worktree is null || worktree.IsDeleted || !Directory.Exists(targetPath))
        {
            MessageBoxes.ShowError(owner, TranslatedStrings.WorktreeNotFound);
            return false;
        }

        if (worktree.IsMain || Directory.Exists(Path.Combine(targetPath, ".git")))
        {
            MessageBoxes.ShowError(owner, string.Format(TranslatedStrings.DeleteMainWorktreeRefused, targetPath));
            return false;
        }

        string currentPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Module.WorkingDir));
        bool isCurrent = string.Equals(currentPath, targetPath, comparison);
        string currentGitPath = Path.Combine(Module.WorkingDir, ".git");
        string targetGitPath = Path.Combine(targetPath, ".git");
        bool isBare = string.Equals(currentPath,
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(Module.WorkingDirGitDir)), comparison);
        if (!isCurrent && !Directory.Exists(currentGitPath) && !isBare)
        {
            try
            {
                if (!File.Exists(currentGitPath) || !File.Exists(targetGitPath))
                {
                    MessageBoxes.ShowError(owner, TranslatedStrings.WorktreeNotFound);
                    return false;
                }

                // Aliases of the same linked worktree read the same .git file even through symlinks.
                isCurrent = string.Equals(File.ReadAllText(currentGitPath), File.ReadAllText(targetGitPath),
                    StringComparison.Ordinal);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                MessageBoxes.ShowError(owner, exception.Message);
                return false;
            }
        }

        if (isCurrent)
        {
            MessageBoxes.ShowError(owner, TranslatedStrings.DeleteCurrentWorktreeRefused);
            return false;
        }

        string confirmation = $"{string.Format(TranslatedStrings.DeleteWorktreeConfirmation, targetPath)}"
                              + $"{Environment.NewLine}{Environment.NewLine}{TranslatedStrings.CannotBeUndone}";
        if (MessageBoxes.Show(owner, confirmation, TranslatedStrings.DeleteWorktreeCaption, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return false;
        }

        return StartCommandLineProcessDialog(owner, Commands.RemoveWorktree(targetPath));
    }

    public bool WorktreeSwitch(IWin32Window? owner, string worktreePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(worktreePath);
        if (BrowseRepo is not FormBrowse browse)
        {
            throw new InvalidOperationException("A repository browser is required to switch worktrees.");
        }

        if (!Directory.Exists(worktreePath) || !GitModule.IsValidGitWorkingDir(worktreePath))
        {
            MessageBoxes.ShowError(owner, TranslatedStrings.DirectoryInvalidRepository);
            return false;
        }

        if (!AppSettings.DontConfirmSwitchWorktree.Value
            && MessageBoxes.Show(owner, string.Format(TranslatedStrings.SwitchWorktreeConfirmation, worktreePath),
                TranslatedStrings.SwitchWorktreeCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return false;
        }

        return browse.OpenRepository(worktreePath);
    }

    #endregion
}
