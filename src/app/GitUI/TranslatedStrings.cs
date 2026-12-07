using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI;

internal sealed class TranslatedStrings : Translate
{
    private static Lazy<TranslatedStrings> _instance = new();

    public static string Since = _instance.Value._since.Text;
    public static string AssumeUnchangedMenu = _instance.Value._assumeUnchangedMenu.Text;
    public static string Until = _instance.Value._until.Text;
    public static string Author = _instance.Value._author.Text;
    public static string Committer = _instance.Value._committer.Text;
    public static string Message = _instance.Value._message.Text;
    public static string DiffContent = _instance.Value._diffContent.Text;
    public static string PathFilter = _instance.Value._pathFilter.Text;
    public static string ShowOnlyFirstParent = _instance.Value._showOnlyFirstParent.Text;
    public static string ShowReflog = _instance.Value._showReflog.Text;
    public static string ShowReflogTooltip = _instance.Value._showReflogTooltip.Text;
    public static string ShowReflogMenu = _instance.Value._showReflogMenu.Text;
    public static string ReflogWindowTitle = _instance.Value._reflogWindowTitle.Text;
    public static string ReflogReference = _instance.Value._reflogReference.Text;
    public static string ReflogSha = _instance.Value._reflogSha.Text;
    public static string ReflogAction = _instance.Value._reflogAction.Text;
    public static string CommandLogTitle = _instance.Value._commandLogTitle.Text;
    public static string ShowCurrentBranchOnly = _instance.Value._showCurrentBranchOnly.Text;
    public static string SimplifyByDecoration = _instance.Value._simplifyByDecoration.Text;
    public static string SkipWorktreeMenu = _instance.Value._skipWorktreeMenu.Text;
    public static string ShowIgnoredFiles = _instance.Value._showIgnoredFiles.Text;
    public static string ShowIndexFlaggedFiles = _instance.Value._showIndexFlaggedFiles.Text;
    public static string ShowLeftPanel = _instance.Value._showLeftPanel.Text;
    public static string ShowSplitView = _instance.Value._showSplitView.Text;
    public static string SettingsCommitTab = _instance.Value._settingsCommitTab.Text;
    public static string SettingsCommitAndPush = _instance.Value._settingsCommitAndPush.Text;
    public static string SettingsComposeCommitMessage = _instance.Value._settingsComposeCommitMessage.Text;

    public static string SettingsEnsureCommitMessageSecondLineEmpty =
        _instance.Value._settingsEnsureCommitMessageSecondLineEmpty.Text;

    public static string SettingsCommitValidation = _instance.Value._settingsCommitValidation.Text;
    public static string SettingsCommitFirstLineLimit = _instance.Value._settingsCommitFirstLineLimit.Text;
    public static string SettingsCommitLineLimit = _instance.Value._settingsCommitLineLimit.Text;

    public static string SettingsCommitRequireEmptySecondLine =
        _instance.Value._settingsCommitRequireEmptySecondLine.Text;

    public static string SettingsCommitInvalidLineLimit = _instance.Value._settingsCommitInvalidLineLimit.Text;
    public static string SettingsCommitValidationRegex = _instance.Value._settingsCommitValidationRegex.Text;
    public static string SettingsCommitInvalidRegex = _instance.Value._settingsCommitInvalidRegex.Text;
    public static string DiffWhitespaceLabel = _instance.Value._diffWhitespaceLabel.Text;
    public static string DiffWhitespaceNone = _instance.Value._diffWhitespaceNone.Text;
    public static string DiffWhitespaceEndOfLine = _instance.Value._diffWhitespaceEndOfLine.Text;
    public static string DiffWhitespaceChanges = _instance.Value._diffWhitespaceChanges.Text;
    public static string DiffWhitespaceAll = _instance.Value._diffWhitespaceAll.Text;
    public static string DiffContextLabel = _instance.Value._diffContextLabel.Text;
    public static string DiffContextDefault = _instance.Value._diffContextDefault.Text;
    public static string DiffContextApply = _instance.Value._diffContextApply.Text;
    public static string DiffContextInvalid = _instance.Value._diffContextInvalid.Text;
    public static string DiffCopyPatch = _instance.Value._diffCopyPatch.Text;
    public static string SettingsHistogramDiff = _instance.Value._settingsHistogramDiff.Text;
    public static string SettingsExactHistoryRenames = _instance.Value._settingsExactHistoryRenames.Text;
    public static string SettingsAutoStashUntracked = _instance.Value._settingsAutoStashUntracked.Text;
    public static string CreateFixupCommitMenu = _instance.Value._createFixupCommitMenu.Text;
    public static string CreateSquashCommitMenu = _instance.Value._createSquashCommitMenu.Text;
    public static string CreateAmendCommitMenu = _instance.Value._createAmendCommitMenu.Text;
    public static string AutosquashReplaceMessage = _instance.Value._autosquashReplaceMessage.Text;
    public static string AutosquashRequiresEditor = _instance.Value._autosquashRequiresEditor.Text;
    public static string AutosquashEmptySubject = _instance.Value._autosquashEmptySubject.Text;
    public static string AutosquashRepositoryChanged = _instance.Value._autosquashRepositoryChanged.Text;
    public static string AutosquashConflictingAmend = _instance.Value._autosquashConflictingAmend.Text;
    public static string CompareToBranchMenu = _instance.Value._compareToBranchMenu.Text;
    public static string CompareToWorkingTreeMenu = _instance.Value._compareToWorkingTreeMenu.Text;
    public static string HelpMenu = _instance.Value._helpMenu.Text;
    public static string UserManualMenu = _instance.Value._userManualMenu.Text;
    public static string UserManualOpenFailed = _instance.Value._userManualOpenFailed.Text;
    public static string SettingsConfirmationsTab = _instance.Value._settingsConfirmationsTab.Text;
    public static string SettingsConfirmAmend = _instance.Value._settingsConfirmAmend.Text;
    public static string SettingsConfirmUndoCommit = _instance.Value._settingsConfirmUndoCommit.Text;
    public static string SettingsConfirmDetachedCommit = _instance.Value._settingsConfirmDetachedCommit.Text;
    public static string SettingsConfirmStashDrop = _instance.Value._settingsConfirmStashDrop.Text;
    public static string FilterIgnoreCase = _instance.Value._filterIgnoreCase.Text;
    public static string FilterCommitLimit = _instance.Value._filterCommitLimit.Text;
    public static string FilterCommitLimitInvalid = _instance.Value._filterCommitLimitInvalid.Text;
    public static string FilterBranchExpressions = _instance.Value._filterBranchExpressions.Text;
    public static string FilterBranchExpressionsHint = _instance.Value._filterBranchExpressionsHint.Text;
    public static string SettingsConfirmSwitchWorktree = _instance.Value._settingsConfirmSwitchWorktree.Text;
    public static string DeleteWorktreeMenu = _instance.Value._deleteWorktreeMenu.Text;
    public static string DeleteCurrentWorktreeRefused = _instance.Value._deleteCurrentWorktreeRefused.Text;
    public static string WorktreeNotFound = _instance.Value._worktreeNotFound.Text;
    public static string AddFilesTitle = _instance.Value._addFilesTitle.Text;
    public static string AddFilesPathspecs = _instance.Value._addFilesPathspecs.Text;
    public static string AddFilesPreview = _instance.Value._addFilesPreview.Text;
    public static string AddFilesPathspecRequired = _instance.Value._addFilesPathspecRequired.Text;
    public static string BisectStartRangeMenu = _instance.Value._bisectStartRangeMenu.Text;
    public static string BisectStartRangeConfirmation = _instance.Value._bisectStartRangeConfirmation.Text;
    public static string CloneBranch = _instance.Value._cloneBranch.Text;
    public static string CloneDepth = _instance.Value._cloneDepth.Text;
    public static string CloneDepthInvalid = _instance.Value._cloneDepthInvalid.Text;
    public static string CloneNoCheckout = _instance.Value._cloneNoCheckout.Text;
    public static string CloneNoCheckoutHint = _instance.Value._cloneNoCheckoutHint.Text;
    public static string CloneBranchScope = _instance.Value._cloneBranchScope.Text;
    public static string CloneBranchScopeDefault = _instance.Value._cloneBranchScopeDefault.Text;
    public static string CloneBranchScopeSingle = _instance.Value._cloneBranchScopeSingle.Text;
    public static string CloneBranchScopeAll = _instance.Value._cloneBranchScopeAll.Text;
    private readonly TranslationString _abortMerge = new("&Abort merge");
    private readonly TranslationString _abortOperation = new("&Abort operation");
    private readonly TranslationString _abortPatch = new("&Abort patch");
    private readonly TranslationString _abortRebase = new("&Abort rebase");
    private readonly TranslationString _aboutClipboardUnavailable = new("The clipboard is unavailable.");
    private readonly TranslationString _aboutCopied = new("Environment information copied.");
    private readonly TranslationString _aboutCopyEnvironment = new("Copy environment information");
    private readonly TranslationString _aboutCopyFailed = new("Could not copy environment information: {0}");
    private readonly TranslationString _aboutGitVersion = new("Git: {0}");
    private readonly TranslationString _aboutGitVersionFailed = new("Could not determine Git version: {0}");
    private readonly TranslationString _aboutOperatingSystem = new("Operating system: {0}");
    private readonly TranslationString _aboutTitle = new("About Git Extensions");
    private readonly TranslationString _activateRemote = new("Activate remote");
    private readonly TranslationString _addFilesPathspecRequired = new("Enter at least one pathspec.");
    private readonly TranslationString _addFilesPathspecs = new("Git pathspecs (one per line):");
    private readonly TranslationString _addFilesPreview = new("Show files");
    private readonly TranslationString _addFilesTitle = new("Add files");
    private readonly TranslationString _addRemote = new("Add remote");
    private readonly TranslationString _addSubmodule = new("Add submodule");
    private readonly TranslationString _addToGitIgnore = new("Add to .gitignore");
    private readonly TranslationString _addUpstreamRemote = new("Add upstream remote");
    private readonly TranslationString _amendCommitCaption = new("Amend commit");

    private readonly TranslationString _amendCommitConfirmation = new("You are about to rewrite history." +
                                                                      Environment.NewLine
                                                                      + "Only use Amend if the commit has not been published yet!" +
                                                                      Environment.NewLine
                                                                      + Environment.NewLine
                                                                      + "Do you want to continue?");

    private readonly TranslationString _amendCommitOption = new("&Amend last commit");
    private readonly TranslationString _annotatedTagOption = new("Create an annotated tag");
    private readonly TranslationString _applyFilter = new("Filter");
    private readonly TranslationString _applyPatchMenu = new("Apply patch file...");

    private readonly TranslationString _archiveChangedPathsOnly =
        new("Take the files that have changed from the revision above to this one and archive only those");

    private readonly TranslationString _archiveFilePathRequired = new("Please choose a local file for the archive.");
    private readonly TranslationString _archiveFormat = new("Archive format");
    private readonly TranslationString _archiveRevisionLabel = new("This revision will be archived:");
    private readonly TranslationString _archiveRevisionMenu = new("Archive revision...");
    private readonly TranslationString _archiveRevisionTitle = new("Archive revision");
    private readonly TranslationString _archiveSaveAs = new("Save as...");
    private readonly TranslationString _archiveSpecificPathsOnly = new("Archive specific paths only");

    private readonly TranslationString _areYouSure =
        new("Are you sure you want to drop the stash? This action cannot be undone.");

    private readonly TranslationString _argumentsText = new("Arguments");
    private readonly TranslationString _assumeUnchangedMenu = new("Assu&me unchanged");
    private readonly TranslationString _author = new("Author");

    private readonly TranslationString _authored = new("authored");
    private readonly TranslationString _authoredAndCommitted = new("authored and committed");

    private readonly TranslationString _autosquashConflictingAmend =
        new("An autosquash commit cannot also amend HEAD. Clear the Amend option before committing.");

    private readonly TranslationString _autosquashEmptySubject =
        new("The selected commit has no subject to match for autosquash.");

    private readonly TranslationString _autosquashReplaceMessage = new("Replace the current commit message?");

    private readonly TranslationString _autosquashRepositoryChanged =
        new("The repository has changed. Select the target commit again before creating an autosquash commit.");

    private readonly TranslationString _autosquashRequiresEditor =
        new("Enable composing commit messages in the application to create an autosquash commit.");

    private readonly TranslationString _autostashRevision = new("autostash");
    private readonly TranslationString _bareRepository = new("Create a bare repository");
    private readonly TranslationString _bisectBadCurrentMenu = new("Mark current revision bad");
    private readonly TranslationString _bisectBadSelectedMenu = new("Mark selected revision bad");

    private readonly TranslationString _bisectGoodCurrentMenu = new("Mark current revision good");
    private readonly TranslationString _bisectGoodSelectedMenu = new("Mark selected revision good");
    private readonly TranslationString _bisectInProgress = new("Bisect in progress");
    private readonly TranslationString _bisectMenu = new("Bisect");
    private readonly TranslationString _bisectSkipCurrentMenu = new("Skip current revision");
    private readonly TranslationString _bisectSkipSelectedMenu = new("Skip selected revision");
    private readonly TranslationString _bisectStartMenu = new("Start bisect");

    private readonly TranslationString _bisectStartRangeConfirmation =
        new("Start bisect with these revisions?\n\nBad: {0}\nGood: {1}");

    private readonly TranslationString _bisectStartRangeMenu = new("Start bisect with selected revisions...");
    private readonly TranslationString _bisectStopMenu = new("Stop bisect");

    private readonly TranslationString _blameCopyWarning =
        new("Could prevent blame from calculating accurate line numbers when blaming previous revisions.");

    private readonly TranslationString _blameDetectInAll =
        new("Detect moved or copied lines from all files in the same commit");

    private readonly TranslationString _blameDetectInFile = new("Detect moved or copied lines within the blamed file");
    private readonly TranslationString _blameFile = new("Blame");
    private readonly TranslationString _blameIgnoreWhitespace = new("Ignore whitespace");
    private readonly TranslationString _blameLoaded = new("Blame loaded");
    private readonly TranslationString _blameSelectedRevision = new("Blame selected revision");

    private readonly TranslationString _bodyNotLoaded =
        new("\n\nFull message text is not present in older commits.\nSelect this commit to populate the full message.");

    private readonly TranslationString _branchCheckedOutInWorktree =
        new("Cannot delete branch '{0}' because it is checked out in a worktree at:\n{1}");

    private readonly TranslationString _branchNamePrompt = new("Branch name:");
    private readonly TranslationString _branchText = new("Branch");
    private readonly TranslationString _branchesText = new("Branches");
    private readonly TranslationString _browseForDirectory = new("Browse...");

    private readonly TranslationString _buttonCheckoutBranch = new("Checkout branch");
    private readonly TranslationString _buttonContinue = new("Continue");
    private readonly TranslationString _buttonCreateBranch = new("Create branch");
    private readonly TranslationString _buttonIgnore = new("Ignore");
    private readonly TranslationString _buttonPush = new("&Push");
    private readonly TranslationString _buttonReportBug = new("Report bug!");
    private readonly TranslationString _buttonViewDetails = new("View details");
    private readonly TranslationString _cancelText = new("Cancel");
    private readonly TranslationString _cannotBeUndone = new("This action cannot be undone.");

    private readonly TranslationString _cannotInitializeRepositoryOnFile =
        new("Cannot initialize a repository on a file.");

    private readonly TranslationString _changeLogTitle = new("Change log");

    private readonly TranslationString _checkoutBranchDiscardChangesMenu = new("Discard local changes and checkout...");
    private readonly TranslationString _checkoutBranchMenu = new("&Checkout");
    private readonly TranslationString _checkoutBranchMergeChangesMenu = new("Checkout with merge of local changes");
    private readonly TranslationString _checkoutBranchStashChangesMenu = new("Stash local changes and checkout...");

    private readonly TranslationString _checkoutFailedChangesStashed =
        new(
            "Checkout failed. Changes included by the auto-stash setting are safe in the stash; excluded files may remain in the working tree.");

    private readonly TranslationString _checkoutRevisionMenu = new("Checkout revision");
    private readonly TranslationString _cherryPickInProgress = new("Cherry-pick in progress");
    private readonly TranslationString _cherryPickMenu = new("&Cherry pick this commit");

    private readonly TranslationString _cherryPickRecordOriginMenu =
        new("Cherry pick this commit (record origin with -x)");

    private readonly TranslationString _cherryPickSelectedMenu = new("Cherry pick the selected commits");
    private readonly TranslationString _chooseDirectory = new("Please choose a directory.");
    private readonly TranslationString _cleanupAction = new("Cleanup");
    private readonly TranslationString _cleanupConfirmCaption = new("Cleanup");

    private readonly TranslationString
        _cleanupConfirmQuestion = new("Are you sure you want to cleanup the repository?");

    private readonly TranslationString _cleanupExcludePaths = new("Exclude the following file path(s):");
    private readonly TranslationString _cleanupIncludePaths = new("Affect the following directory path(s) only:");
    private readonly TranslationString _cleanupLog = new("Log:");
    private readonly TranslationString _cleanupNoOutput = new("No untracked files matched the cleanup options.");
    private readonly TranslationString _cleanupOnePathPerLine = new("(one path per line)");

    private readonly TranslationString _cleanupPathOutsideRepository =
        new("The selected path must be inside the repository.");

    private readonly TranslationString _cleanupPathRequired = new("Add at least one path to each enabled path filter.");
    private readonly TranslationString _cleanupPreview = new("Preview");
    private readonly TranslationString _cleanupRemoveAllFiles = new("Remove all untracked files");
    private readonly TranslationString _cleanupRemoveDirectories = new("Remove untracked directories");
    private readonly TranslationString _cleanupRemoveIgnoredFiles = new("Remove only ignored untracked files");
    private readonly TranslationString _cleanupRemoveNonIgnoredFiles = new("Remove only non-ignored untracked files");

    private readonly TranslationString _cleanupRemoveUntrackedGroup =
        new("Remove untracked files from working directory");

    private readonly TranslationString _cleanupRepositoryMenu = new("Clean working directory...");
    private readonly TranslationString _cleanupRepositoryTitle = new("Clean working directory");
    private readonly TranslationString _cleanupSubmodulesRecursive = new("Clean submodules recursively");
    private readonly TranslationString _clearFilter = new("Clear");
    private readonly TranslationString _cloneBranch = new("Branch or tag (empty for remote default):");

    private readonly TranslationString _cloneBranchScope = new("Branches to fetch:");
    private readonly TranslationString _cloneBranchScopeAll = new("All branches");
    private readonly TranslationString _cloneBranchScopeDefault = new("Git default");
    private readonly TranslationString _cloneBranchScopeSingle = new("Single branch");
    private readonly TranslationString _cloneDepth = new("Depth (empty for full history):");

    private readonly TranslationString _cloneDepthInvalid =
        new("Enter a positive whole number for clone depth, or leave it empty.");

    private readonly TranslationString _cloneNoCheckout = new("Do not check out files after cloning");

    private readonly TranslationString _cloneNoCheckoutHint =
        new("Branch selection and submodule initialization are unavailable without a checkout.");

    private readonly TranslationString _closeText = new("Close");
    private readonly TranslationString _combinedDiff = new("Combined diff");

    private readonly TranslationString _commandLogCopy = new("Copy all");
    private readonly TranslationString _commandLogExport = new("Export to file...");
    private readonly TranslationString _commandLogTitle = new("Git Command Log");
    private readonly TranslationString _commandText = new("Command");
    private readonly TranslationString _commitAndPush = new("Commit and push");
    private readonly TranslationString _commitAuthor = new("Author (name <email>)");
    private readonly TranslationString _commitButton = new("&Commit");
    private readonly TranslationString _commitFiles = new("Commit files");
    private readonly TranslationString _commitGpgDefault = new("Use Git configuration");
    private readonly TranslationString _commitGpgDefaultKey = new("Sign with default key");
    private readonly TranslationString _commitGpgDisabled = new("Do not sign");
    private readonly TranslationString _commitGpgKeyId = new("GPG key ID");
    private readonly TranslationString _commitGpgSigning = new("Commit signing");
    private readonly TranslationString _commitGpgSpecificKey = new("Sign with specific key");
    private readonly TranslationString _commitMenu = new("_Commit...");
    private readonly TranslationString _commitMessageHistory = new("Previous commit messages");
    private readonly TranslationString _commitMessageWatermark = new("Enter commit message");

    private readonly TranslationString _commitMsgFirstLineInvalid = new(
        "First line of commit message contains too many characters."
        + Environment.NewLine + "Do you want to continue?");

    private readonly TranslationString _commitMsgLineInvalid = new(
        "The following line of commit message contains too many characters:"
        + Environment.NewLine + Environment.NewLine + "{0}" + Environment.NewLine + Environment.NewLine +
        "Do you want to continue?");

    private readonly TranslationString _commitMsgRegExNotMatched = new("Commit message does not match RegEx."
                                                                       + Environment.NewLine +
                                                                       "Do you want to continue?");

    private readonly TranslationString _commitMsgSecondLineNotEmpty = new("Second line of commit message is not empty."
                                                                          + Environment.NewLine +
                                                                          "Do you want to continue?");

    private readonly TranslationString _commitResetAuthor = new("Reset author to committer");
    private readonly TranslationString _commitTemplateName = new("Template name");
    private readonly TranslationString _commitTemplateRegex = new("Enable branch regex expansion");

    private readonly TranslationString _commitTemplateRegexHint =
        new("Use {{pattern}}[group] to extract text from the branch name. The default group is 1.");

    private readonly TranslationString _commitTemplateText = new("Template message");
    private readonly TranslationString _commitTemplates = new("Commit templates");

    private readonly TranslationString _commitValidationCaption = new("Commit validation");
    private readonly TranslationString _committed = new("committed");
    private readonly TranslationString _committer = new("Committer");
    private readonly TranslationString _compareRevisionsFileCount = new("{0} changed file(s)");
    private readonly TranslationString _compareRevisionsMenu = new("Compare _revisions...");
    private readonly TranslationString _compareRevisionsWindowTitle = new("Compare {0}..{1}");

    private readonly TranslationString _compareToBranchMenu = new("Compare with branch...");
    private readonly TranslationString _compareToHeadMenu = new("Compare with current HEAD...");
    private readonly TranslationString _compareToWorkingTreeMenu = new("Compare with working tree");
    private readonly TranslationString _compressGitDatabaseMenu = new("Compress git database");

    private readonly TranslationString _confirmCheckoutDiscardChanges =
        new("This may discard tracked changes and untracked files that conflict with checkout '{0}'. Continue?");

    private readonly TranslationString _confirmDeleteBranch = new("Delete branch '{0}'?");

    private readonly TranslationString _confirmDeleteLocalTrackingBranch =
        new("Also delete the local tracking branch '{0}'? Git will refuse if it has unmerged commits.");

    private readonly TranslationString _confirmDeleteRemote = new("Delete remote '{0}'?");

    private readonly TranslationString _confirmDeleteRemoteBranch =
        new(
            "Delete remote branch '{0}' from '{1}'? This may make commits unreachable. The local branch that tracks it, if any, will remain.");

    private readonly TranslationString _confirmDeleteTag = new("Delete tag '{0}'? This cannot be undone.");

    private readonly TranslationString _confirmDiscardChanges =
        new("Discard changes in {0} file(s)? This cannot be undone.");

    private readonly TranslationString _confirmDiscardChangesAndDelete =
        new("Discard changes in {0} file(s)? New files will be deleted. This cannot be undone.");

    private readonly TranslationString _confirmDiscardSelectedLines =
        new("Discard the selected lines? This cannot be undone.");

    private readonly TranslationString _confirmForceDeleteBranch =
        new("Force-delete branch '{0}' even if it is not fully merged?");

    private readonly TranslationString _confirmForcePush =
        new("Force push '{0}' to '{1}'? This can overwrite commits on the remote.");

    private readonly TranslationString _confirmHardResetToRevision =
        new("Reset to this commit and discard all local changes? This cannot be undone.");

    private readonly TranslationString _confirmReapplyStashedChanges =
        new("Checkout to '{0}' succeeded. Reapply the stashed changes? The stash will be kept.");

    private readonly TranslationString _confirmRemoveSubmodule =
        new("Remove submodule '{0}' from this repository? Its working directory will not be deleted.");

    private readonly TranslationString _confirmResetAllChanges =
        new("Reset all tracked files to HEAD? All staged and unstaged changes will be lost. This cannot be undone.");

    private readonly TranslationString _confirmStashClear = new("Delete all stashes? This cannot be undone.");
    private readonly TranslationString _confirmStashDrop = new("Drop '{0}'? The stashed changes will be lost.");

    private readonly TranslationString _contScrollToNextFileOnlyWithAlt =
        new("Enable automatic continuous scroll (without ALT button)");

    private readonly TranslationString _containedInBranchesText = new("Contained in branches:");

    private readonly TranslationString _containedInCurrentCommitText =
        new("'{0}' is contained in the currently selected commit");

    private readonly TranslationString _containedInNoBranchText = new("Contained in no branch");
    private readonly TranslationString _containedInNoTagText = new("Contained in no tag");
    private readonly TranslationString _containedInTagsText = new("Contained in tags:");
    private readonly TranslationString _continueAfterResolution = new("All conflicts resolved: continue");
    private readonly TranslationString _continueRebase = new("&Continue rebase");
    private readonly TranslationString _copyAuthorMenu = new("Author");
    private readonly TranslationString _copyFullHashMenu = new("Full hash");
    private readonly TranslationString _copyFullPathMenu = new("Copy full path");
    private readonly TranslationString _copyHashAndSubjectMenu = new("Short hash and subject");
    private readonly TranslationString _copyMenu = new("Copy");
    private readonly TranslationString _copyPathMenu = new("Copy path");
    private readonly TranslationString _copyShortHashMenu = new("Short hash");
    private readonly TranslationString _copySubjectMenu = new("Subject");
    private readonly TranslationString _createAmendCommitMenu = new("Create an amend commit...");
    private readonly TranslationString _createBranchMenu = new("Create &branch here...");
    private readonly TranslationString _createBranchWithoutCheckoutMenu = new("Create branch here without checkout...");

    private readonly TranslationString _createFixupCommitMenu = new("Create a fixup commit...");
    private readonly TranslationString _createOrphanBranchMenu = new("Create orphan branch here...");
    private readonly TranslationString _createPullRequest = new("Create pull request");
    private readonly TranslationString _createSquashCommitMenu = new("Create a squash commit...");
    private readonly TranslationString _createTagMenu = new("Create tag...");

    private readonly TranslationString _createWorktree = new("Create worktree...");
    private readonly TranslationString _darkTheme = new("Dark theme");
    private readonly TranslationString _deactivateRemote = new("Deactivate remote");
    private readonly TranslationString _deleteBranchMenu = new("&Delete branch");
    private readonly TranslationString _deleteCurrentWorktreeRefused = new("The current worktree cannot be deleted.");
    private readonly TranslationString _deleteIndexLockMenu = new("Delete index.lock");

    private readonly TranslationString _deleteMainWorktreeRefused =
        new(
            "{0} is the main worktree of the repository.\n\nDeleting it would delete the repository itself, with all of its branches and stashes, so git refuses to remove it as well.");

    private readonly TranslationString _deleteRemote = new("Delete remote");
    private readonly TranslationString _deleteRemoteBranchMenu = new("Delete remote branch");
    private readonly TranslationString _deleteTagMenu = new("Delete tag");
    private readonly TranslationString _deleteWorktreeCaption = new("Delete worktree");

    private readonly TranslationString _deleteWorktreeConfirmation =
        new("Are you sure you want to delete the worktree at {0}?");

    private readonly TranslationString _deleteWorktreeFailed = new("Failed to delete worktree: {0}");
    private readonly TranslationString _deleteWorktreeMenu = new("Delete worktree...");

    private readonly TranslationString _detachedHeadPushError =
        new("HEAD is detached; check out a branch before pushing");

    private readonly TranslationString _diffBaseWith = new("Diff BASE with");
    private readonly TranslationString _diffContent = new("Diff contains");
    private readonly TranslationString _diffContextApply = new("Apply");
    private readonly TranslationString _diffContextDefault = new("Git default");

    private readonly TranslationString _diffContextInvalid =
        new("Enter a non-negative whole number of context lines, or leave it empty for the Git default.");

    private readonly TranslationString _diffContextLabel = new("Context lines:");

    private readonly TranslationString _diffCopyPatch = new("Copy patch");
    private readonly TranslationString _diffLoaded = new("Diff loaded");
    private readonly TranslationString _diffRange = new("Range diff");
    private readonly TranslationString _diffSelectedRevision = new("View selected revision's diff");

    private readonly TranslationString _diffSelectedWithRememberedFile = new("&Diff with \"{0}\"");
    private readonly TranslationString _diffToolRevisionsMenu = new("Compare in the diff tool");

    private readonly TranslationString _diffToolWorkingTreeMenu = new("Open working tree changes in the diff tool");
    private readonly TranslationString _diffWhitespaceAll = new("Ignore all");
    private readonly TranslationString _diffWhitespaceChanges = new("Ignore changes");
    private readonly TranslationString _diffWhitespaceEndOfLine = new("Ignore at end of line");

    private readonly TranslationString _diffWhitespaceLabel = new("Whitespace:");
    private readonly TranslationString _diffWhitespaceNone = new("Do not ignore");
    private readonly TranslationString _diffWithParent = new("Diff with A ");

    private readonly TranslationString _directoryIsNotAValidRepository =
        new("The selected item is not a valid git repository.");

    private readonly TranslationString _discardSelectedFiles = new("&Discard selected");

    private readonly TranslationString _discardSelectedLines = new("Discard selected line(s)");
    private readonly TranslationString _donateOpenFailed = new("Could not open the donation page: {0}");
    private readonly TranslationString _donateTitle = new("Donate");
    private readonly TranslationString _dontShowAgain = new("&Don't show me this message again");
    private readonly TranslationString _editRebaseTodo = new("Edit todo...");
    private readonly TranslationString _enterBranchNameError = new("Please enter a branch name");
    private readonly TranslationString _enterCommitMessageError = new("Please enter commit message");
    private readonly TranslationString _enterTagNameError = new("Please enter a tag name.");
    private readonly TranslationString _error = new("Error");

    private readonly TranslationString _errorCaptionFailedDeleteFile = new("Failed to delete file");
    private readonly TranslationString _errorCaptionFailedDeleteFolder = new("Failed to delete directory");
    private readonly TranslationString _errorCaptionNotOnBranch = new("Not on a branch");

    private readonly TranslationString _errorPuTtyNotFound = new("SSH agent could not be found");
    private readonly TranslationString _errorSshKeyNotFound = new("SSH key file could not be found");
    private readonly TranslationString _errorSshPuTtyInstalled = new("Is PuTTY installed?");
    private readonly TranslationString _errorSshPuTtyNotConfigured = new("PuTTY is not configured as SSH client");

    private readonly TranslationString _errorSshPuTtyWhereConfigure =
        new("SSH client can be configured in Settings > SSH.");

    private readonly TranslationString _exitCodeText = new("Exit code");

    private readonly TranslationString _externalErrorDescription =
        new("error from git or from other external application");

    private readonly TranslationString _failedToLoadAnAssembly = new("Failed to load an assembly");

    private readonly TranslationString
        _failedToLoadFileOrAssemblyFormat = new("Could not load file or assembly '{0}'.");

    private readonly TranslationString _failedToLoadFileOrAssemblyText =
        new("Most of the times the error is temporary, likely caused by Windows Update.");

    private readonly TranslationString _failedToLoadPlugin = new("Plugin loading failure");

    private readonly TranslationString _failedToLoadPluginPopupText = new(@"Fail to load a plugin. Error:

{0}

Copy error details to clipboard?");

    private readonly TranslationString _fetchUrl = new("Fetch URL:");
    private readonly TranslationString _fileHistory = new("History");
    private readonly TranslationString _fileHistoryLoaded = new("File history loaded");
    private readonly TranslationString _fileHistoryWindowTitle = new("File history: {0}");
    private readonly TranslationString _filePreviewFailed = new("Could not display the file: {0}");
    private readonly TranslationString _fileTree = new("File tree");

    private readonly TranslationString _filterBranchExpressions = new("Use branch or revision expressions");

    private readonly TranslationString _filterBranchExpressionsHint =
        new("Space-separated branches, wildcards or revision ranges");

    private readonly TranslationString _filterCommitLimit = new("Limit commits (0 = unlimited)");

    private readonly TranslationString _filterCommitLimitInvalid =
        new("Enter a non-negative whole number for the commit limit.");

    private readonly TranslationString _filterCurrentBranchOnly = new("Show current branch only");
    private readonly TranslationString _filterDateFrom = new("Commits since (date)");
    private readonly TranslationString _filterDateTo = new("Commits until (date)");

    private readonly TranslationString _filterFileInGrid = new("Filter file in &grid");
    private readonly TranslationString _filterFirstParent = new("Show only first parent");
    private readonly TranslationString _filterHideMerges = new("Hide merge commits");
    private readonly TranslationString _filterIgnoreCase = new("Ignore case");
    private readonly TranslationString _filterPath = new("Only commits touching path");
    private readonly TranslationString _filterReflog = new("Show reflog references");
    private readonly TranslationString _filterSimplifyByDecoration = new("Simplify by decoration");
    private readonly TranslationString _findInFile = new("Find");
    private readonly TranslationString _forceDeleteBranchMenu = new("Force delete branch");
    private readonly TranslationString _forceFull = new("Force");
    private readonly TranslationString _forceLabel = new("Force:");
    private readonly TranslationString _forceNone = new("Do not force");
    private readonly TranslationString _forcePushMenu = new("Force push (with &lease)");
    private readonly TranslationString _forceWithLease = new("Force with lease");
    private readonly TranslationString _forkCloneRepo = new("Fork or clone a repository");
    private readonly TranslationString _formatPatchMenu = new("Format patch...");
    private readonly TranslationString _gitCommitTemplate = new("Git commit template");

    private readonly TranslationString _gitDubiousOwnershipHeader =
        new("Do you want to trust this repository by adding a security exception?");

    private readonly TranslationString _gitDubiousOwnershipHideGitCommandOutput = new("Hide git command output...");
    private readonly TranslationString _gitDubiousOwnershipOpenRepositoryFolder = new("Open repository in Explorer");
    private readonly TranslationString _gitDubiousOwnershipSeeGitCommandOutput = new("See git command output...");

    private readonly TranslationString _gitDubiousOwnershipText = new(
        @"Git detected a security problem that prevents opening the repository.
Git-tracked directories are considered unsafe if they are owned by someone other than the current user.

To be able to open this repository, you need to either:
- add a security exception for the repository to make git trust it, or
- correct the ownership of the repository.");

    private readonly TranslationString _gitDubiousOwnershipTrustRepository = new("Trust this repository");
    private readonly TranslationString _gitMaintenanceMenu = new("Git maintenance");

    // Dubious ownership popup
    private readonly TranslationString _gitSecurityError = new("Git security error");
    private readonly TranslationString _goToCommitMenu = new("_Go to commit...");

    private readonly TranslationString _goToCommitNotLoaded =
        new("Revision {0} was found but is not in the loaded history.");

    private readonly TranslationString _goToCommitPrompt = new("Revision (hash, branch, tag or expression):");
    private readonly TranslationString _goToSuperprojectMenu = new("Go to parent repository");
    private readonly TranslationString _helpMenu = new("&Help");
    private readonly TranslationString _hideErrorMessage = new("Hide error message...");
    private readonly TranslationString _ignoringReference = new("\"{0}\" is not a Git revision and will be ignored.");
    private readonly TranslationString _includeUntrackedFilesInStash = new("Include untracked files");
    private readonly TranslationString _initializeRepository = new("Initialize repository...");
    private readonly TranslationString _interactiveRebaseTitle = new("Interactive rebase");
    private readonly TranslationString _invalidBranchNameError = new("The branch name is not valid");
    private readonly TranslationString _invalidMainlineParentError = new("Enter a number between 1 and {0}.");
    private readonly TranslationString _invalidTagNameError = new("The tag name is not valid.");
    private readonly TranslationString _invisibleCommitText = new("'{0}' is not currently visible");

    private readonly TranslationString _isLocalBranch = new("is a local branch");
    private readonly TranslationString _isRemoteBranch = new("is a remote branch");
    private readonly TranslationString _isTag = new("is a tag");
    private readonly TranslationString _isTrackedByBranchAheadBehind = new("is tracked by [{0}]   {1}");
    private readonly TranslationString _isTrackingRemote = new("is tracking [{0}]");
    private readonly TranslationString _keepIndexWhenStashing = new("Keep index");
    private readonly TranslationString _lightTheme = new("Light theme");
    private readonly TranslationString _loadingDataText = new("Loading data...");
    private readonly TranslationString _local = new("Local");

    private readonly TranslationString _mainInstructionNotOnBranch = new("You are not working on a branch");
    private readonly TranslationString _mainlineParentPrompt = new("Mainline parent number (1-{0}):");
    private readonly TranslationString _mainlineParentPromptTitle = new("Select mainline parent");
    private readonly TranslationString _manageWorktrees = new("Manage worktrees...");
    private readonly TranslationString _markBisectAsBad = new("Marked as bad in bisect");
    private readonly TranslationString _markBisectAsGood = new("Marked as good in bisect");
    private readonly TranslationString _mergeAllowFastForward = new("Allow fast-forward");
    private readonly TranslationString _mergeAllowUnrelatedHistories = new("Allow unrelated histories");
    private readonly TranslationString _mergeBranchMenu = new("&Merge into current branch");
    private readonly TranslationString _mergeExecute = new("Merge");
    private readonly TranslationString _mergeInProgress = new("Merge in progress");

    private readonly TranslationString _mergeIncludeLog = new("Include merged commit summaries in the message (--log)");
    private readonly TranslationString _mergeMessageHint = new("Leave empty for the generated message");
    private readonly TranslationString _mergeMessageLabel = new("Merge commit message:");
    private readonly TranslationString _mergeNoCommit = new("Do not commit the merge automatically");
    private readonly TranslationString _mergeOptionsBranchPrompt = new("Merge branch '{0}' into the current branch.");
    private readonly TranslationString _mergeOptionsTitle = new("Merge options");
    private readonly TranslationString _mergeSquash = new("Squash commits (do not create a merge commit)");
    private readonly TranslationString _mergeStrategyDefault = new("Default");
    private readonly TranslationString _mergeStrategyLabel = new("Strategy:");
    private readonly TranslationString _message = new("Message");
    private readonly TranslationString _moreFilters = new("More filters...");
    private readonly TranslationString _moreFiltersTitle = new("History filters");
    private readonly TranslationString _moveDown = new("Move down");
    private readonly TranslationString _moveUp = new("Move up");
    private readonly TranslationString _nextHunk = new("Next hunk");
    private readonly TranslationString _no = new("No");

    private readonly TranslationString _noBranch = new("no branch");

    private readonly TranslationString _noChanges = new("No changes");

    private readonly TranslationString _noDiffToolConfiguredError =
        new("No diff tool is configured. Set diff.tool in Settings > Git configuration.");

    private readonly TranslationString _noRemoteConfiguredError = new("No remote is configured for this repository");
    private readonly TranslationString _noResultsFound = new("<No results found>");
    private readonly TranslationString _noRevision = new("No revision");
    private readonly TranslationString _noStagedChangesError = new("There are no staged changes");
    private readonly TranslationString _noSubmodulesConfigured = new("No submodules are configured.");
    private readonly TranslationString _noVerifyCommitOption = new("&Skip hooks (--no-verify)");

    private readonly TranslationString _nonexistingGitRevision = new("Git revision does not exist");
    private readonly TranslationString _notConfigured = new("{0} not configured");
    private readonly TranslationString _nothingToStashError = new("There are no changes to stash");

    private readonly TranslationString _offerResolveStashConflicts =
        new("Applying this stash caused conflicts. Would you like to open the conflict resolution window?");

    private readonly TranslationString _okText = new("OK");
    private readonly TranslationString _open = new("Open");
    private readonly TranslationString _openFileMenu = new("Open file");
    private readonly TranslationString _openMergeTool = new("Open in merge tool");
    private readonly TranslationString _openReport = new("Open report");
    private readonly TranslationString _openWithDifftoolMenu = new("Open with difftool");
    private readonly TranslationString _openWithGitExtensions = new("&Open with Git Extensions");
    private readonly TranslationString _patchApplyButton = new("Apply");
    private readonly TranslationString _patchFileReadError = new("Unable to read the selected patch file.");

    private readonly TranslationString _patchIgnoreWhitespace = new("Ignore whitespace changes");
    private readonly TranslationString _patchInProgress = new("Patch application in progress");
    private readonly TranslationString _patchOptionsTitle = new("Apply patch options");
    private readonly TranslationString _pathFilter = new("Path filter");
    private readonly TranslationString _pluginsMenu = new("&Plugins");
    private readonly TranslationString _previousHunk = new("Previous hunk");
    private readonly TranslationString _pruneWorktrees = new("Prune worktrees");
    private readonly TranslationString _pullAutoStash = new("Auto-stash local changes");
    private readonly TranslationString _pullExecute = new("Pull");
    private readonly TranslationString _pullMergeMenu = new("&Pull (merge)");
    private readonly TranslationString _pullModeFetchOnly = new("Fetch only");
    private readonly TranslationString _pullModeMerge = new("Merge fetched changes");
    private readonly TranslationString _pullModeRebase = new("Rebase onto fetched changes");
    private readonly TranslationString _pullOptionsTitle = new("Pull");
    private readonly TranslationString _pullPrune = new("Prune remote-tracking branches");
    private readonly TranslationString _pullRebaseMenu = new("Pull (&rebase)");
    private readonly TranslationString _pullUnshallow = new("Fetch the full history (unshallow)");
    private readonly TranslationString _pushExecute = new("Push");
    private readonly TranslationString _pushMenu = new("Pu&sh");
    private readonly TranslationString _pushOptionsTitle = new("Push");
    private readonly TranslationString _pushScopeAllBranches = new("All branches");
    private readonly TranslationString _pushScopeCurrentBranch = new("Current branch ({0})");
    private readonly TranslationString _pushScopeTags = new("All tags");
    private readonly TranslationString _pushTrackUpstream = new("Track the remote branch as upstream");
    private readonly TranslationString _pushUrl = new("Push URL (optional):");
    private readonly TranslationString _rebaseAutoStash = new("Stash and restore local changes automatically");
    private readonly TranslationString _rebaseAutosquash = new("Autosquash fixup commits");

    private readonly TranslationString _rebaseCommitterDateIsAuthorDate =
        new("Use the original author date as the committer date");

    private readonly TranslationString _rebaseDetachedHeadError = new("Cannot rebase while HEAD is detached.");
    private readonly TranslationString _rebaseExecute = new("Rebase");
    private readonly TranslationString _rebaseIgnoreDate = new("Use the current date as the author date");
    private readonly TranslationString _rebaseInProgress = new("Rebase in progress");

    private readonly TranslationString _rebaseInteractive =
        new("Interactive rebase (use the configured editor to edit the commit plan)");

    private readonly TranslationString _rebaseOntoMenu = new("Rebase current branch onto this branch");

    private readonly TranslationString _rebaseOperationInProgressError =
        new("Another Git operation is already in progress.");

    private readonly TranslationString _rebaseOptionsBranchPrompt = new("Rebase the current branch onto '{0}'.");
    private readonly TranslationString _rebaseOptionsTitle = new("Rebase options");
    private readonly TranslationString _rebasePreserveMerges = new("Preserve merge commits");
    private readonly TranslationString _rebaseRangeUpstreamPrompt = new("Upstream revision (exclusive)");

    private readonly TranslationString _rebaseRangeUpstreamRequired =
        new("Enter the upstream revision for the rebase range.");

    private readonly TranslationString
        _rebaseSameBranchError = new("The current branch cannot be rebased onto itself.");

    private readonly TranslationString _rebaseSpecificRange = new("Rebase commits after a specific revision");
    private readonly TranslationString _rebaseTargetRequired = new("Select a branch to rebase onto.");

    private readonly TranslationString _rebaseTodoFirstCannotSquash =
        new("The first commit cannot be squashed or fixed up.");

    private readonly TranslationString _recoveryActionStateChanged =
        new("The repository operation changed; no recovery command was run");

    private readonly TranslationString _reflogAction = new("Action");
    private readonly TranslationString _reflogReference = new("Reference");
    private readonly TranslationString _reflogSha = new("SHA");
    private readonly TranslationString _reflogWindowTitle = new("Reflog");
    private readonly TranslationString _refreshConflicts = new("Refresh conflicts");
    private readonly TranslationString _remote = new("Remote");
    private readonly TranslationString _remoteAlreadyExistsError = new("A remote named \"{0}\" already exists.");
    private readonly TranslationString _remoteBranchHint = new("Leave empty for the default branch");
    private readonly TranslationString _remoteBranchLabel = new("Remote branch:");

    private readonly TranslationString _remoteInError = new("{0}\n\nRemote: {1}");
    private readonly TranslationString _remoteInactive = new("{0} (inactive)");

    private readonly TranslationString _remoteLabel = new("Remote:");
    private readonly TranslationString _remoteManagementMenu = new("Manage remotes...");
    private readonly TranslationString _remoteManagementTitle = new("Manage remotes");
    private readonly TranslationString _remoteName = new("Remote name:");
    private readonly TranslationString _remoteNameRequiredError = new("Enter a name for the remote.");
    private readonly TranslationString _remoteUrlRequiredError = new("Enter a fetch URL for the remote.");
    private readonly TranslationString _remotesText = new("Remotes");
    private readonly TranslationString _removeAllInvalidRepositories = new("Remove all {0} invalid repositories");
    private readonly TranslationString _removeSelectedInvalidRepository = new("Remove the selected invalid repository");
    private readonly TranslationString _removeSubmodule = new("Remove");
    private readonly TranslationString _renameBranchMenu = new("Rename branch");

    private readonly TranslationString _reportBugText =
        new("If you think this was caused by Git Extensions, you can report a bug for the team to investigate.");

    private readonly TranslationString _reportIssue = new("Report the issue");

    private readonly TranslationString _reportIssueDescription =
        new($"for the team to investigate - if you think this was caused by {AppSettings.ApplicationName}");

    private readonly TranslationString _reportReproducedIssueDescription =
        new("If you can consistently reproduce the issue, please report it.");

    private readonly TranslationString _repositoryDirectory = new("Repository directory");
    private readonly TranslationString _resetAllChangesMenu = new("&Reset all changes...");
    private readonly TranslationString _resetChangesCaption = new("Reset changes");
    private readonly TranslationString _resetCurrentBranchToRevisionMenu = new("Reset current branch to this commit");

    private readonly TranslationString _resetFileToFirstParentMenu = new("Reset file to first parent");
    private readonly TranslationString _resetFileToSelectedRevisionMenu = new("Reset file to selected revision");
    private readonly TranslationString _resetHardToRevisionMenu = new("Hard: discard all local changes");
    private readonly TranslationString _resetHardToRevisionTitle = new("Reset current branch");

    private readonly TranslationString _resetKeepToRevisionMenu =
        new("Keep: update working tree unless local changes conflict");

    private readonly TranslationString _resetMergeToRevisionMenu = new("Merge: keep non-conflicting local changes");
    private readonly TranslationString _resetMixedToRevisionMenu = new("Mixed: reset index, keep working tree");

    private readonly TranslationString _resetOtherBranchChanged =
        new("The selected branch has changed or is now checked out. No branch was reset.");

    private readonly TranslationString _resetOtherBranchConfirmation =
        new("Move branch '{0}' from {1} to {2}? This can discard commits from the branch.");

    private readonly TranslationString _resetOtherBranchDestination = new("Destination commit: {0}");
    private readonly TranslationString _resetOtherBranchMenu = new("Reset another branch to this commit...");
    private readonly TranslationString _resetOtherBranchNone = new("No other local branch is available to reset.");
    private readonly TranslationString _resetSelectedLines = new("Reset selected line(s)");

    private readonly TranslationString _resetSelectedLinesConfirmation =
        new("Are you sure you want to reset the changes to the selected lines?");

    private readonly TranslationString _resetSoftToRevisionMenu = new("Soft: keep index and working tree");
    private readonly TranslationString _resolveMergeConflicts = new("Resolve conflicts...");
    private readonly TranslationString _restartApplication = new($"Restart {AppSettings.ApplicationName}");

    private readonly TranslationString _restartApplicationDescription =
        new("Usually restarting the application solves the issue.\r\nSometimes Windows may need to be restarted too.");

    private readonly TranslationString _revertCommitMenu = new("&Revert this commit");
    private readonly TranslationString _revertInProgress = new("Revert in progress");

    private readonly TranslationString _revertNoCommitMenu =
        new("Revert this commit without committing (edit message later)");

    private readonly TranslationString _revertSelectedMenu = new("Revert the selected commits");
    private readonly TranslationString _revisionFilterAuthor = new("Author");
    private readonly TranslationString _revisionFilterCommitter = new("Committer");
    private readonly TranslationString _revisionFilterMessage = new("Commit message");
    private readonly TranslationString _revisionFilterWatermark = new("Search revisions...");

    private readonly TranslationString _rotInactive = new("[ Inactive ]");
    private readonly TranslationString _saveArchiveAs = new("Save archive as");
    private readonly TranslationString _saveRemote = new("Save remote");
    private readonly TranslationString _saveStashOptions = new("Save");
    private readonly TranslationString _searchRepositoryObjects = new("Filter repository objects...");
    private readonly TranslationString _searchRevisionFiles = new("Filter current directory...");
    private readonly TranslationString _searchingFor = new("Searching for: ");

    private readonly TranslationString _seeErrorMessage = new("See error message...");
    private readonly TranslationString _selectOnlyOneOrTwoRevisions = new("Select only one or two revisions. Abort.");
    private readonly TranslationString _settingsApplicationTab = new("Application");

    private readonly TranslationString _settingsAutoStashUntracked =
        new("Include untracked files when automatically stashing");

    private readonly TranslationString _settingsCloseProcessDialog =
        new("Close process dialogs when the command succeeds");

    private readonly TranslationString _settingsCommitAndPush = new("Show commit and push button");

    private readonly TranslationString _settingsCommitFirstLineLimit =
        new("Maximum characters in the first line (0 disables)");

    private readonly TranslationString _settingsCommitInvalidLineLimit =
        new("Enter a whole number for each commit message line limit.");

    private readonly TranslationString _settingsCommitInvalidRegex =
        new("Invalid commit message regular expression: {0}");

    private readonly TranslationString _settingsCommitLineLimit = new("Maximum characters per line (0 disables)");
    private readonly TranslationString _settingsCommitRequireEmptySecondLine = new("Require an empty second line");

    private readonly TranslationString _settingsCommitTab = new("Commit");

    private readonly TranslationString _settingsCommitValidation = new("Commit message validation");

    private readonly TranslationString _settingsCommitValidationRegex =
        new("Commit message regular expression (empty disables)");

    private readonly TranslationString
        _settingsComposeCommitMessage = new("Compose commit messages in the application");

    private readonly TranslationString _settingsConfirmAmend = new("Confirm before amending a commit");

    private readonly TranslationString _settingsConfirmDetachedCommit =
        new("Confirm before committing on a detached HEAD");

    private readonly TranslationString _settingsConfirmStashDrop = new("Confirm before dropping a stash");

    private readonly TranslationString _settingsConfirmSwitchWorktree = new("Confirm before switching worktrees");
    private readonly TranslationString _settingsConfirmUndoCommit = new("Confirm before undoing the last commit");
    private readonly TranslationString _settingsConfirmationsTab = new("Confirmations");

    private readonly TranslationString _settingsEnsureCommitMessageSecondLineEmpty =
        new("Insert an empty second line in commit messages");

    private readonly TranslationString _settingsExactHistoryRenames = new("Follow only exact renames in file history");

    private readonly TranslationString _settingsGitTab = new("Git configuration");
    private readonly TranslationString _settingsHistogramDiff = new("Use the histogram algorithm for diffs");
    private readonly TranslationString _settingsMenu = new("&Settings...");
    private readonly TranslationString _settingsNormaliseBranchName = new("Normalise new branch names");
    private readonly TranslationString _settingsRebaseAutoStash = new("Auto-stash local changes when rebasing");
    private readonly TranslationString _settingsSave = new("Save");
    private readonly TranslationString _settingsScopeGlobal = new("Global (user)");
    private readonly TranslationString _settingsScopeLabel = new("Configuration level:");
    private readonly TranslationString _settingsScopeLocal = new("Local (repository)");
    private readonly TranslationString _settingsShowAuthorDate = new("Show the author date in the revision grid");
    private readonly TranslationString _settingsShowGitStatus = new("Show the Git status in the toolbar");

    private readonly TranslationString _settingsTitle = new("Settings");

    private readonly TranslationString _settingsTypeToFind = new("Type to find");
    private readonly TranslationString _settingsUnset = new("(not set)");
    private readonly TranslationString _showCurrentBranchOnly = new("Show current branch only");

    private readonly TranslationString _showDiffForAllParentsText =
        new("Show file differences for all parents in browse dialog");

    private readonly TranslationString _showDiffForAllParentsTooltip = new(
        @"Show all differences between the selected commits, not limiting to only one difference.

- For a single selected commit, show the difference with its parent commit.
- For a single selected merge commit, show the difference with all parents.
- For two selected commits with a common ancestor (BASE), show the difference
between the commits as well as the difference from BASE to the selected commits.
See documentation for more details about icons and range diffs.
- For multiple selected commits (up to four), show the difference for
all the first selected with the last selected commit.
- For more than four selected commits, show the difference from the first to
the last selected commit.");

    private readonly TranslationString _showIgnoredFiles = new("Show ignored files");
    private readonly TranslationString _showInFileTree = new("Show in File tree");

    private readonly TranslationString _showInFolderMenu = new("Show in folder");

    private readonly TranslationString _showIndexFlaggedFiles =
        new("Show files with assume-unchanged or skip-worktree flags");

    private readonly TranslationString _showLeftPanel = new("Show left panel");
    private readonly TranslationString _showOnlyFirstParent = new("Show only first parent");
    private readonly TranslationString _showReflog = new("Show reflog");
    private readonly TranslationString _showReflogMenu = new("Show reflo&g...");
    private readonly TranslationString _showReflogTooltip = new("Show all reflog references");
    private readonly TranslationString _showSplitView = new("Show split view");
    private readonly TranslationString _signOffCommitOption = new("S&ign off");
    private readonly TranslationString _signatureBad = new("Bad signature");
    private readonly TranslationString _signatureExpired = new("Signature has expired");
    private readonly TranslationString _signatureGood = new("Good signature");
    private readonly TranslationString _signatureKeyExpired = new("Signing key has expired");
    private readonly TranslationString _signatureKeyRevoked = new("Signing key has been revoked");
    private readonly TranslationString _signatureNone = new("Commit is not signed");
    private readonly TranslationString _signatureTab = new("Commit signature");
    private readonly TranslationString _signatureUnknownTrust = new("Good signature with unknown trust");
    private readonly TranslationString _signatureUnverifiable = new("Signature could not be verified");
    private readonly TranslationString _signatureVerificationFailed = new("Signature verification failed");
    private readonly TranslationString _simplifyByDecoration = new("Simplify by decoration");

    // FormRevisionFilter
    private readonly TranslationString _since = new("Since");
    private readonly TranslationString _skipRebase = new("&Skip commit");
    private readonly TranslationString _skipWorktreeMenu = new("S&kip worktree");

    private readonly TranslationString _sortBy = new("&Sort by");
    private readonly TranslationString _sortGroupBy = new("&Sort and group by");
    private readonly TranslationString _sortOrder = new("&Sort order");

    private readonly TranslationString _sparseDescription =
        new(
            "Enable cone-mode sparse checkout for selected directories. Root files remain included. An existing sparse checkout must be disabled before configuring it here.");

    private readonly TranslationString _sparseDirectories =
        new("Directories relative to the repository root (one per line):");

    private readonly TranslationString _sparseDisable = new("Disable sparse checkout");

    private readonly TranslationString _sparseDisableConfirm =
        new("Disable sparse checkout and restore the full working tree? Git may refuse if files would be overwritten.");

    private readonly TranslationString _sparseDisabled = new("Sparse checkout is disabled.");
    private readonly TranslationString _sparseEnable = new("Enable sparse checkout");

    private readonly TranslationString _sparseEnableConfirm =
        new(
            "Enable sparse checkout? Git will update the working tree, replace any previously saved sparse rules and may enable worktree-specific configuration.");

    private readonly TranslationString _sparseEnabled =
        new("Sparse checkout is enabled. Existing rules cannot be edited here.");

    private readonly TranslationString _sparseInvalidDirectories =
        new("Enter at least one valid directory, one per line.");

    private readonly TranslationString _sparseOperationError = new("Sparse checkout operation failed: {0}");
    private readonly TranslationString _sparseReadError = new("Could not read sparse checkout state: {0}");
    private readonly TranslationString _sparseRefresh = new("Refresh state");

    private readonly TranslationString _sparseRefreshAfterFailure =
        new("The operation did not succeed. Refresh the state before trying again.");

    private readonly TranslationString _sparseStateChanged =
        new(
            "The repository or sparse checkout state changed. Refresh the state or reopen this dialog before trying again.");

    private readonly TranslationString _sparseTitle = new("Sparse working copy");
    private readonly TranslationString _sparseUnknown = new("Sparse checkout state is unknown.");
    private readonly TranslationString _stageConflictResolution = new("Stage selected resolution");
    private readonly TranslationString _stageSelectedFiles = new("&Stage selected");

    private readonly TranslationString _stageSelectedLines = new("Stage selected line(s)");
    private readonly TranslationString _stagedChanges = new("Staged changes");
    private readonly TranslationString _startRebase = new("Start rebase");
    private readonly TranslationString _stashApplyMenu = new("&Apply stash");
    private readonly TranslationString _stashChangesMenu = new("&Stash changes...");
    private readonly TranslationString _stashClearButton = new("Clear all");

    private readonly TranslationString _stashDropConfirmTitle = new("Drop Stash Confirmation");
    private readonly TranslationString _stashDropMenu = new("&Drop stash");
    private readonly TranslationString _stashManagerMenu = new("Manage stashes...");
    private readonly TranslationString _stashManagerTitle = new("Stash manager");
    private readonly TranslationString _stashMessagePrompt = new("Stash message (optional):");
    private readonly TranslationString _stashOptionsMenu = new("Stash options...");
    private readonly TranslationString _stashOptionsTitle = new("Stash options");
    private readonly TranslationString _stashPopMenu = new("&Pop stash");
    private readonly TranslationString _stashSelectedFiles = new("Stash selected");
    private readonly TranslationString _stashStagedMenu = new("Stash staged");
    private readonly TranslationString _stashesText = new("Stashes");
    private readonly TranslationString _submoduleBranch = new("Branch (optional)");
    private readonly TranslationString _submoduleForce = new("Force");
    private readonly TranslationString _submoduleLocalPath = new("Local path");
    private readonly TranslationString _submoduleModified = new("Modified");
    private readonly TranslationString _submoduleNotInitialized = new("Not initialized");
    private readonly TranslationString _submoduleSync = new("Synchronize URLs");
    private readonly TranslationString _submoduleUpToDate = new("Up-to-date");
    private readonly TranslationString _submoduleUpdate = new("Update / initialize");
    private readonly TranslationString _submoduleUrl = new("Path to submodule");
    private readonly TranslationString _submodulesCheck = new("Check that they are pushed");
    private readonly TranslationString _submodulesLabel = new("Submodules:");
    private readonly TranslationString _submodulesNone = new("Ignore");
    private readonly TranslationString _submodulesOnDemand = new("Push on demand");
    private readonly TranslationString _submodulesText = new("Submodules");
    private readonly TranslationString _switchWorktreeCaption = new("Open worktree");

    private readonly TranslationString _switchWorktreeConfirmation = new("Switch to worktree at {0}?");

    private readonly TranslationString _systemTheme = new("Follow system theme");
    private readonly TranslationString _tag = new("Tag");
    private readonly TranslationString _tagAlreadyExistsError = new("A tag with this name already exists.");
    private readonly TranslationString _tagMessagePrompt = new("Tag message:");
    private readonly TranslationString _tagMessageRequiredError = new("Enter a message for the annotated tag.");
    private readonly TranslationString _tagNamePrompt = new("Tag name:");
    private readonly TranslationString _tagOptionsTitle = new("Create tag");
    private readonly TranslationString _tagRevisionRequiredError = new("Select a commit to create the tag on.");
    private readonly TranslationString _tagsAll = new("Fetch all tags");
    private readonly TranslationString _tagsDefault = new("Default");
    private readonly TranslationString _tagsLabel = new("Tags:");
    private readonly TranslationString _tagsNone = new("Fetch no tags");
    private readonly TranslationString _tagsText = new("Tags");
    private readonly TranslationString _tarFileFilter = new("Tar file (*.tar)");
    private readonly TranslationString _undoLastCommitCaption = new("Undo last commit");

    private readonly TranslationString _undoLastCommitConfirmation =
        new("You will still be able to find all the commit's changes in the staging area\n\nDo you want to continue?");

    private readonly TranslationString _undoLastCommitMenu = new("&Undo last commit...");

    private readonly TranslationString _unhandledErrorCopied = new("Error details copied.");
    private readonly TranslationString _unhandledErrorCopyFailed = new("Could not copy error details: {0}");
    private readonly TranslationString _unhandledErrorTitle = new("Unexpected error");

    private readonly TranslationString _unhandledErrorWarning =
        new(
            "An unexpected error occurred. The application may be unstable. Review the details for sensitive information before sharing them.");

    private readonly TranslationString _uninterestingDiffOmitted = new("Uninteresting diff hunks are omitted.");

    private readonly TranslationString _unrecognizedConflictOperation =
        new("Unresolved conflicts are present; the active operation could not be identified");

    private readonly TranslationString _unrecognizedOperationInProgress =
        new("A Git operation is in progress, but its state could not be identified");

    private readonly TranslationString _unresolvedConflicts = new("Unresolved conflicts remain");
    private readonly TranslationString _unstageSelectedFiles = new("&Unstage selected");
    private readonly TranslationString _unstageSelectedLines = new("Unstage selected line(s)");
    private readonly TranslationString _unstagedChanges = new("Unstaged changes");
    private readonly TranslationString _until = new("Until");
    private readonly TranslationString _useOursResolution = new("Use ours");
    private readonly TranslationString _useTheirsResolution = new("Use theirs");
    private readonly TranslationString _userManualMenu = new("User &manual");
    private readonly TranslationString _userManualOpenFailed = new("Could not open the user manual: {0}");
    private readonly TranslationString _verifyDeleteLostFoundTags = new("Delete LOST_FOUND tags");
    private readonly TranslationString _verifyDeleteTagsCaption = new("Delete LOST_FOUND tags");

    private readonly TranslationString _verifyDeleteTagsConfirm =
        new("Are you sure you want to delete all LOST_FOUND tags?");

    private readonly TranslationString _verifyFullCheck = new("Check alternate object pools");
    private readonly TranslationString _verifyNoReflogs = new("Ignore reflogs");
    private readonly TranslationString _verifyObjectTypes = new("Object types");
    private readonly TranslationString _verifyOptions = new("Verification options");
    private readonly TranslationString _verifyPrune = new("Remove dangling objects");
    private readonly TranslationString _verifyPruneCaption = new("Remove dangling objects");
    private readonly TranslationString _verifyPruneConfirm = new("Are you sure you want to delete dangling objects?");
    private readonly TranslationString _verifyRecoverSelected = new("Recover selected objects");
    private readonly TranslationString _verifyRepositoryMenu = new("Verify repository...");
    private readonly TranslationString _verifyRepositoryTitle = new("Verify repository");
    private readonly TranslationString _verifySaveLostFound = new("Save to lost-found");
    private readonly TranslationString _verifyScan = new("Scan");
    private readonly TranslationString _verifySelectObjects = new("Select at least one object to recover.");
    private readonly TranslationString _verifyShowCommitsAndTags = new("Show commits and tags");
    private readonly TranslationString _verifyShowOtherObjects = new("Show blobs, trees, and other objects");
    private readonly TranslationString _verifyShowUnreachable = new("Show unreachable objects");
    private readonly TranslationString _view = new("&View");
    private readonly TranslationString _viewPatchMenu = new("View patch file...");
    private readonly TranslationString _viewPullRequest = new("View pull requests");
    private readonly TranslationString _warning = new("Warning");
    private readonly TranslationString _wasTrackingRemote = new("was tracking [{0}], but the remote is gone");
    private readonly TranslationString _workingDirectoryText = new("Working directory");
    private readonly TranslationString _workingTree = new("Working tree");
    private readonly TranslationString _workingTreeStatusSummary = new("{0} changed, {1} untracked");
    private readonly TranslationString _worktreeDirectoryNotFound = new("Worktree directory does not exist: {0}");

    private readonly TranslationString _worktreeNotFound =
        new("The selected worktree no longer exists or is not registered.");

    private readonly TranslationString _worktreesText = new("Worktrees");
    private readonly TranslationString _yes = new("Yes");
    private readonly TranslationString _zipFileFilter = new("Zip file (*.zip)");

    // public only because of FormTranslate
    public TranslatedStrings()
    {
        Translator.Translate(this, AppSettings.CurrentTranslation);
    }

    public static string Error
    {
        get => _instance.Value._error.Text;
    }

    public static string Warning
    {
        get => _instance.Value._warning.Text;
    }

    public static string Yes
    {
        get => _instance.Value._yes.Text;
    }

    public static string No
    {
        get => _instance.Value._no.Text;
    }

    public static string Ok
    {
        get => _instance.Value._okText.Text;
    }

    public static string Cancel
    {
        get => _instance.Value._cancelText.Text;
    }

    public static string RemoteLabel
    {
        get => _instance.Value._remoteLabel.Text;
    }

    public static string RemoteBranchLabel
    {
        get => _instance.Value._remoteBranchLabel.Text;
    }

    public static string RemoteBranchHint
    {
        get => _instance.Value._remoteBranchHint.Text;
    }

    public static string TagsLabel
    {
        get => _instance.Value._tagsLabel.Text;
    }

    public static string TagsDefault
    {
        get => _instance.Value._tagsDefault.Text;
    }

    public static string TagsAll
    {
        get => _instance.Value._tagsAll.Text;
    }

    public static string TagsNone
    {
        get => _instance.Value._tagsNone.Text;
    }

    public static string PullOptionsTitle
    {
        get => _instance.Value._pullOptionsTitle.Text;
    }

    public static string PullModeMerge
    {
        get => _instance.Value._pullModeMerge.Text;
    }

    public static string PullModeRebase
    {
        get => _instance.Value._pullModeRebase.Text;
    }

    public static string PullModeFetchOnly
    {
        get => _instance.Value._pullModeFetchOnly.Text;
    }

    public static string PullUnshallow
    {
        get => _instance.Value._pullUnshallow.Text;
    }

    public static string PullPrune
    {
        get => _instance.Value._pullPrune.Text;
    }

    public static string PullAutoStash
    {
        get => _instance.Value._pullAutoStash.Text;
    }

    public static string PullExecute
    {
        get => _instance.Value._pullExecute.Text;
    }

    public static string PushOptionsTitle
    {
        get => _instance.Value._pushOptionsTitle.Text;
    }

    public static string PushScopeCurrentBranch
    {
        get => _instance.Value._pushScopeCurrentBranch.Text;
    }

    public static string PushScopeAllBranches
    {
        get => _instance.Value._pushScopeAllBranches.Text;
    }

    public static string PushScopeTags
    {
        get => _instance.Value._pushScopeTags.Text;
    }

    public static string PushTrackUpstream
    {
        get => _instance.Value._pushTrackUpstream.Text;
    }

    public static string PushExecute
    {
        get => _instance.Value._pushExecute.Text;
    }

    public static string ForceLabel
    {
        get => _instance.Value._forceLabel.Text;
    }

    public static string ForceNone
    {
        get => _instance.Value._forceNone.Text;
    }

    public static string ForceWithLease
    {
        get => _instance.Value._forceWithLease.Text;
    }

    public static string ForceFull
    {
        get => _instance.Value._forceFull.Text;
    }

    public static string SubmodulesLabel
    {
        get => _instance.Value._submodulesLabel.Text;
    }

    public static string SubmodulesNone
    {
        get => _instance.Value._submodulesNone.Text;
    }

    public static string SubmodulesCheck
    {
        get => _instance.Value._submodulesCheck.Text;
    }

    public static string SubmodulesOnDemand
    {
        get => _instance.Value._submodulesOnDemand.Text;
    }

    public static string SettingsTitle
    {
        get => _instance.Value._settingsTitle.Text;
    }

    public static string SettingsApplicationTab
    {
        get => _instance.Value._settingsApplicationTab.Text;
    }

    public static string SettingsGitTab
    {
        get => _instance.Value._settingsGitTab.Text;
    }

    public static string SettingsScopeLabel
    {
        get => _instance.Value._settingsScopeLabel.Text;
    }

    public static string SettingsScopeGlobal
    {
        get => _instance.Value._settingsScopeGlobal.Text;
    }

    public static string SettingsScopeLocal
    {
        get => _instance.Value._settingsScopeLocal.Text;
    }

    public static string SettingsUnset
    {
        get => _instance.Value._settingsUnset.Text;
    }

    public static string SettingsSave
    {
        get => _instance.Value._settingsSave.Text;
    }

    public static string SettingsRebaseAutoStash
    {
        get => _instance.Value._settingsRebaseAutoStash.Text;
    }

    public static string SettingsCloseProcessDialog
    {
        get => _instance.Value._settingsCloseProcessDialog.Text;
    }

    public static string SettingsNormaliseBranchName
    {
        get => _instance.Value._settingsNormaliseBranchName.Text;
    }

    public static string SettingsShowAuthorDate
    {
        get => _instance.Value._settingsShowAuthorDate.Text;
    }

    public static string SettingsShowGitStatus
    {
        get => _instance.Value._settingsShowGitStatus.Text;
    }

    public static string SettingsMenu
    {
        get => _instance.Value._settingsMenu.Text;
    }

    public static string CherryPickRecordOriginMenu
    {
        get => _instance.Value._cherryPickRecordOriginMenu.Text;
    }

    public static string RevertNoCommitMenu
    {
        get => _instance.Value._revertNoCommitMenu.Text;
    }

    public static string CherryPickSelectedMenu
    {
        get => _instance.Value._cherryPickSelectedMenu.Text;
    }

    public static string RevertSelectedMenu
    {
        get => _instance.Value._revertSelectedMenu.Text;
    }

    public static string DiffToolWorkingTreeMenu
    {
        get => _instance.Value._diffToolWorkingTreeMenu.Text;
    }

    public static string DiffToolRevisionsMenu
    {
        get => _instance.Value._diffToolRevisionsMenu.Text;
    }

    public static string NoDiffToolConfiguredError
    {
        get => _instance.Value._noDiffToolConfiguredError.Text;
    }

    public static string CommandLogCopy
    {
        get => _instance.Value._commandLogCopy.Text;
    }

    public static string CommandLogExport
    {
        get => _instance.Value._commandLogExport.Text;
    }

    public static string PatchIgnoreWhitespace
    {
        get => _instance.Value._patchIgnoreWhitespace.Text;
    }

    public static string PatchOptionsTitle
    {
        get => _instance.Value._patchOptionsTitle.Text;
    }

    public static string PatchApplyButton
    {
        get => _instance.Value._patchApplyButton.Text;
    }

    public static string SystemTheme
    {
        get => _instance.Value._systemTheme.Text;
    }

    public static string MergeIncludeLog
    {
        get => _instance.Value._mergeIncludeLog.Text;
    }

    public static string UnstageSelectedLines
    {
        get => _instance.Value._unstageSelectedLines.Text;
    }

    public static string DiscardSelectedLines
    {
        get => _instance.Value._discardSelectedLines.Text;
    }

    public static string ConfirmDiscardSelectedLines
    {
        get => _instance.Value._confirmDiscardSelectedLines.Text;
    }

    public static string Close
    {
        get => _instance.Value._closeText.Text;
    }

    public static string DontShowAgain
    {
        get => _instance.Value._dontShowAgain.Text;
    }

    public static string ButtonContinue
    {
        get => _instance.Value._buttonContinue.Text;
    }

    public static string ButtonCheckoutBranch
    {
        get => _instance.Value._buttonCheckoutBranch.Text;
    }

    public static string ButtonCreateBranch
    {
        get => _instance.Value._buttonCreateBranch.Text;
    }

    public static string InitializeRepository
    {
        get => _instance.Value._initializeRepository.Text;
    }

    public static string RepositoryDirectory
    {
        get => _instance.Value._repositoryDirectory.Text;
    }

    public static string BrowseForDirectory
    {
        get => _instance.Value._browseForDirectory.Text;
    }

    public static string BareRepository
    {
        get => _instance.Value._bareRepository.Text;
    }

    public static string ChooseDirectory
    {
        get => _instance.Value._chooseDirectory.Text;
    }

    public static string CannotInitializeRepositoryOnFile
    {
        get => _instance.Value._cannotInitializeRepositoryOnFile.Text;
    }

    public static string ButtonIgnore
    {
        get => _instance.Value._buttonIgnore.Text;
    }

    public static string ButtonPush
    {
        get => _instance.Value._buttonPush.Text;
    }

    public static string ButtonReportBug
    {
        get => _instance.Value._buttonReportBug.Text;
    }

    public static string ButtonViewDetails
    {
        get => _instance.Value._buttonViewDetails.Text;
    }

    public static string ContainedInCurrentCommit
    {
        get => _instance.Value._containedInCurrentCommitText.Text;
    }

    public static string ContainedInBranches
    {
        get => _instance.Value._containedInBranchesText.Text;
    }

    public static string ContainedInNoBranch
    {
        get => _instance.Value._containedInNoBranchText.Text;
    }

    public static string ContainedInTags
    {
        get => _instance.Value._containedInTagsText.Text;
    }

    public static string ContainedInNoTag
    {
        get => _instance.Value._containedInNoTagText.Text;
    }

    public static string InvisibleCommit
    {
        get => _instance.Value._invisibleCommitText.Text;
    }

    public static string CreatePullRequest
    {
        get => _instance.Value._createPullRequest.Text;
    }

    public static string ForkCloneRepo
    {
        get => _instance.Value._forkCloneRepo.Text;
    }

    public static string ViewPullRequest
    {
        get => _instance.Value._viewPullRequest.Text;
    }

    public static string AddUpstreamRemote
    {
        get => _instance.Value._addUpstreamRemote.Text;
    }

    public static string Branch
    {
        get => _instance.Value._branchText.Text;
    }

    public static string Branches
    {
        get => _instance.Value._branchesText.Text;
    }

    public static string Remotes
    {
        get => _instance.Value._remotesText.Text;
    }

    public static string Tags
    {
        get => _instance.Value._tagsText.Text;
    }

    public static string Stashes
    {
        get => _instance.Value._stashesText.Text;
    }

    public static string Submodules
    {
        get => _instance.Value._submodulesText.Text;
    }

    public static string RemoveSubmodule
    {
        get => _instance.Value._removeSubmodule.Text;
    }

    public static string ConfirmRemoveSubmodule
    {
        get => _instance.Value._confirmRemoveSubmodule.Text;
    }

    public static string AddSubmodule
    {
        get => _instance.Value._addSubmodule.Text;
    }

    public static string SubmoduleUrl
    {
        get => _instance.Value._submoduleUrl.Text;
    }

    public static string SubmoduleLocalPath
    {
        get => _instance.Value._submoduleLocalPath.Text;
    }

    public static string SubmoduleBranch
    {
        get => _instance.Value._submoduleBranch.Text;
    }

    public static string SubmoduleForce
    {
        get => _instance.Value._submoduleForce.Text;
    }

    public static string SubmoduleUpdate
    {
        get => _instance.Value._submoduleUpdate.Text;
    }

    public static string SubmoduleSync
    {
        get => _instance.Value._submoduleSync.Text;
    }

    public static string SubmoduleNotInitialized
    {
        get => _instance.Value._submoduleNotInitialized.Text;
    }

    public static string SubmoduleModified
    {
        get => _instance.Value._submoduleModified.Text;
    }

    public static string SubmoduleUpToDate
    {
        get => _instance.Value._submoduleUpToDate.Text;
    }

    public static string NoSubmodulesConfigured
    {
        get => _instance.Value._noSubmodulesConfigured.Text;
    }

    public static string FormatPatchMenu
    {
        get => _instance.Value._formatPatchMenu.Text;
    }

    public static string ApplyPatchMenu
    {
        get => _instance.Value._applyPatchMenu.Text;
    }

    public static string ViewPatchMenu
    {
        get => _instance.Value._viewPatchMenu.Text;
    }

    public static string ArchiveRevisionMenu
    {
        get => _instance.Value._archiveRevisionMenu.Text;
    }

    public static string ArchiveRevisionTitle
    {
        get => _instance.Value._archiveRevisionTitle.Text;
    }

    public static string SelectOnlyOneOrTwoRevisions
    {
        get => _instance.Value._selectOnlyOneOrTwoRevisions.Text;
    }

    public static string ArchiveFormat
    {
        get => _instance.Value._archiveFormat.Text;
    }

    public static string ArchiveSpecificPathsOnly
    {
        get => _instance.Value._archiveSpecificPathsOnly.Text;
    }

    public static string ArchiveChangedPathsOnly
    {
        get => _instance.Value._archiveChangedPathsOnly.Text;
    }

    public static string ArchiveRevisionLabel
    {
        get => _instance.Value._archiveRevisionLabel.Text;
    }

    public static string ArchiveSaveAs
    {
        get => _instance.Value._archiveSaveAs.Text;
    }

    public static string SaveArchiveAs
    {
        get => _instance.Value._saveArchiveAs.Text;
    }

    public static string ZipFileFilter
    {
        get => _instance.Value._zipFileFilter.Text;
    }

    public static string TarFileFilter
    {
        get => _instance.Value._tarFileFilter.Text;
    }

    public static string ArchiveFilePathRequired
    {
        get => _instance.Value._archiveFilePathRequired.Text;
    }

    public static string PluginsMenu
    {
        get => _instance.Value._pluginsMenu.Text;
    }

    public static string VerifyRepositoryMenu
    {
        get => _instance.Value._verifyRepositoryMenu.Text;
    }

    public static string GitMaintenanceMenu
    {
        get => _instance.Value._gitMaintenanceMenu.Text;
    }

    public static string CompressGitDatabaseMenu
    {
        get => _instance.Value._compressGitDatabaseMenu.Text;
    }

    public static string DeleteIndexLockMenu
    {
        get => _instance.Value._deleteIndexLockMenu.Text;
    }

    public static string VerifyRepositoryTitle
    {
        get => _instance.Value._verifyRepositoryTitle.Text;
    }

    public static string VerifyOptions
    {
        get => _instance.Value._verifyOptions.Text;
    }

    public static string VerifyObjectTypes
    {
        get => _instance.Value._verifyObjectTypes.Text;
    }

    public static string VerifyShowUnreachable
    {
        get => _instance.Value._verifyShowUnreachable.Text;
    }

    public static string VerifyFullCheck
    {
        get => _instance.Value._verifyFullCheck.Text;
    }

    public static string VerifyNoReflogs
    {
        get => _instance.Value._verifyNoReflogs.Text;
    }

    public static string VerifyShowCommitsAndTags
    {
        get => _instance.Value._verifyShowCommitsAndTags.Text;
    }

    public static string VerifyShowOtherObjects
    {
        get => _instance.Value._verifyShowOtherObjects.Text;
    }

    public static string VerifyScan
    {
        get => _instance.Value._verifyScan.Text;
    }

    public static string VerifySaveLostFound
    {
        get => _instance.Value._verifySaveLostFound.Text;
    }

    public static string VerifyRecoverSelected
    {
        get => _instance.Value._verifyRecoverSelected.Text;
    }

    public static string VerifyPrune
    {
        get => _instance.Value._verifyPrune.Text;
    }

    public static string VerifyDeleteLostFoundTags
    {
        get => _instance.Value._verifyDeleteLostFoundTags.Text;
    }

    public static string VerifySelectObjects
    {
        get => _instance.Value._verifySelectObjects.Text;
    }

    public static string VerifyPruneConfirm
    {
        get => _instance.Value._verifyPruneConfirm.Text;
    }

    public static string VerifyPruneCaption
    {
        get => _instance.Value._verifyPruneCaption.Text;
    }

    public static string VerifyDeleteTagsConfirm
    {
        get => _instance.Value._verifyDeleteTagsConfirm.Text;
    }

    public static string VerifyDeleteTagsCaption
    {
        get => _instance.Value._verifyDeleteTagsCaption.Text;
    }

    public static string CleanupRepositoryMenu
    {
        get => _instance.Value._cleanupRepositoryMenu.Text;
    }

    public static string CleanupRepositoryTitle
    {
        get => _instance.Value._cleanupRepositoryTitle.Text;
    }

    public static string CleanupRemoveUntrackedGroup
    {
        get => _instance.Value._cleanupRemoveUntrackedGroup.Text;
    }

    public static string CleanupRemoveAllFiles
    {
        get => _instance.Value._cleanupRemoveAllFiles.Text;
    }

    public static string CleanupRemoveNonIgnoredFiles
    {
        get => _instance.Value._cleanupRemoveNonIgnoredFiles.Text;
    }

    public static string CleanupRemoveIgnoredFiles
    {
        get => _instance.Value._cleanupRemoveIgnoredFiles.Text;
    }

    public static string CleanupRemoveDirectories
    {
        get => _instance.Value._cleanupRemoveDirectories.Text;
    }

    public static string CleanupSubmodulesRecursive
    {
        get => _instance.Value._cleanupSubmodulesRecursive.Text;
    }

    public static string CleanupIncludePaths
    {
        get => _instance.Value._cleanupIncludePaths.Text;
    }

    public static string CleanupExcludePaths
    {
        get => _instance.Value._cleanupExcludePaths.Text;
    }

    public static string CleanupOnePathPerLine
    {
        get => _instance.Value._cleanupOnePathPerLine.Text;
    }

    public static string CleanupPreview
    {
        get => _instance.Value._cleanupPreview.Text;
    }

    public static string CleanupAction
    {
        get => _instance.Value._cleanupAction.Text;
    }

    public static string CleanupLog
    {
        get => _instance.Value._cleanupLog.Text;
    }

    public static string CleanupConfirmQuestion
    {
        get => _instance.Value._cleanupConfirmQuestion.Text;
    }

    public static string CleanupConfirmCaption
    {
        get => _instance.Value._cleanupConfirmCaption.Text;
    }

    public static string CleanupPathRequired
    {
        get => _instance.Value._cleanupPathRequired.Text;
    }

    public static string CleanupPathOutsideRepository
    {
        get => _instance.Value._cleanupPathOutsideRepository.Text;
    }

    public static string CleanupNoOutput
    {
        get => _instance.Value._cleanupNoOutput.Text;
    }

    public static string PatchFileReadError
    {
        get => _instance.Value._patchFileReadError.Text;
    }

    public static string Worktrees
    {
        get => _instance.Value._worktreesText.Text;
    }

    public static string BodyNotLoaded
    {
        get => _instance.Value._bodyNotLoaded.Text;
    }

    public static string SearchingFor
    {
        get => _instance.Value._searchingFor.Text;
    }

    public static string FindInFile
    {
        get => _instance.Value._findInFile.Text;
    }

    public static string LoadingData
    {
        get => _instance.Value._loadingDataText.Text;
    }

    public static string UninterestingDiffOmitted
    {
        get => _instance.Value._uninterestingDiffOmitted.Text;
    }

    public static string NoResultsFound
    {
        get => _instance.Value._noResultsFound.Text;
    }

    public static string Local
    {
        get => _instance.Value._local.Text;
    }

    public static string Tag
    {
        get => _instance.Value._tag.Text;
    }

    public static string Remote
    {
        get => _instance.Value._remote.Text;
    }

    public static string OpenWithDifftoolMenu
    {
        get => _instance.Value._openWithDifftoolMenu.Text;
    }

    public static string OpenWithGitExtensions
    {
        get => _instance.Value._openWithGitExtensions.Text;
    }

    public static string FilterFileInGrid
    {
        get => _instance.Value._filterFileInGrid.Text;
    }

    public static string ContScrollToNextFileOnlyWithAlt
    {
        get => _instance.Value._contScrollToNextFileOnlyWithAlt.Text;
    }

    public static string NoRevision
    {
        get => _instance.Value._noRevision.Text;
    }

    public static string OpenReport
    {
        get => _instance.Value._openReport.Text;
    }

    public static string Authored
    {
        get => _instance.Value._authored.Text;
    }

    public static string Committed
    {
        get => _instance.Value._committed.Text;
    }

    public static string AuthoredAndCommitted
    {
        get => _instance.Value._authoredAndCommitted.Text;
    }

    public static string MarkBisectAsGood
    {
        get => _instance.Value._markBisectAsGood.Text;
    }

    public static string MarkBisectAsBad
    {
        get => _instance.Value._markBisectAsBad.Text;
    }

    public static string ErrorCaptionFailedDeleteFile
    {
        get => _instance.Value._errorCaptionFailedDeleteFile.Text;
    }

    public static string ErrorCaptionFailedDeleteFolder
    {
        get => _instance.Value._errorCaptionFailedDeleteFolder.Text;
    }

    public static string ErrorCaptionNotOnBranch
    {
        get => _instance.Value._errorCaptionNotOnBranch.Text;
    }

    public static string ErrorFileNotFound
    {
        get => _instance.Value._errorPuTtyNotFound.Text;
    }

    public static string ErrorSshKeyNotFound
    {
        get => _instance.Value._errorSshKeyNotFound.Text;
    }

    public static string ErrorSshPuTtyInstalled
    {
        get => _instance.Value._errorSshPuTtyInstalled.Text;
    }

    public static string ErrorSshPuTtyNotConfigured
    {
        get => _instance.Value._errorSshPuTtyNotConfigured.Text;
    }

    public static string ErrorSshPuTtyWhereConfigure
    {
        get => _instance.Value._errorSshPuTtyWhereConfigure.Text;
    }

    public static string IsLocalBranch
    {
        get => _instance.Value._isLocalBranch.Text;
    }

    public static string IsRemoteBranch
    {
        get => _instance.Value._isRemoteBranch.Text;
    }

    public static string IsTag
    {
        get => _instance.Value._isTag.Text;
    }

    public static string IsTrackedByBranchAheadBehind
    {
        get => _instance.Value._isTrackedByBranchAheadBehind.Text;
    }

    public static string IsTrackingRemote
    {
        get => _instance.Value._isTrackingRemote.Text;
    }

    public static string WasTrackingRemote
    {
        get => _instance.Value._wasTrackingRemote.Text;
    }

    public static string ErrorInstructionNotOnBranch
    {
        get => _instance.Value._mainInstructionNotOnBranch.Text;
    }

    public static string NoBranch
    {
        get => _instance.Value._noBranch.Text;
    }

    public static string RemoveSelectedInvalidRepository
    {
        get => _instance.Value._removeSelectedInvalidRepository.Text;
    }

    public static string RemoveAllInvalidRepositories
    {
        get => _instance.Value._removeAllInvalidRepositories.Text;
    }

    public static string Open
    {
        get => _instance.Value._open.Text;
    }

    public static string DirectoryInvalidRepository
    {
        get => _instance.Value._directoryIsNotAValidRepository.Text;
    }

    public static string SortBy
    {
        get => _instance.Value._sortBy.Text;
    }

    public static string SortGroupBy
    {
        get => _instance.Value._sortGroupBy.Text;
    }

    public static string SortOrder
    {
        get => _instance.Value._sortOrder.Text;
    }

    public static string DiffSelectedWithRememberedFile
    {
        get => _instance.Value._diffSelectedWithRememberedFile.Text;
    }

    public static string DiffWithParent
    {
        get => _instance.Value._diffWithParent.Text;
    }

    public static string DiffBaseWith
    {
        get => _instance.Value._diffBaseWith.Text;
    }

    public static string DiffRange
    {
        get => _instance.Value._diffRange.Text;
    }

    public static string CombinedDiff
    {
        get => _instance.Value._combinedDiff.Text;
    }

    public static string ShowDiffForAllParentsText
    {
        get => _instance.Value._showDiffForAllParentsText.Text;
    }

    public static string ShowDiffForAllParentsTooltip
    {
        get => _instance.Value._showDiffForAllParentsTooltip.Text;
    }

    public static string StageSelectedLines
    {
        get => _instance.Value._stageSelectedLines.Text;
    }

    public static string StageSelectedFiles
    {
        get => _instance.Value._stageSelectedFiles.Text;
    }

    public static string UnstageSelectedFiles
    {
        get => _instance.Value._unstageSelectedFiles.Text;
    }

    public static string AddToGitIgnore
    {
        get => _instance.Value._addToGitIgnore.Text;
    }

    public static string StashSelectedFiles
    {
        get => _instance.Value._stashSelectedFiles.Text;
    }

    public static string StagedChanges
    {
        get => _instance.Value._stagedChanges.Text;
    }

    public static string UnstagedChanges
    {
        get => _instance.Value._unstagedChanges.Text;
    }

    public static string MoreFilters
    {
        get => _instance.Value._moreFilters.Text;
    }

    public static string MoreFiltersTitle
    {
        get => _instance.Value._moreFiltersTitle.Text;
    }

    public static string FilterDateFrom
    {
        get => _instance.Value._filterDateFrom.Text;
    }

    public static string FilterDateTo
    {
        get => _instance.Value._filterDateTo.Text;
    }

    public static string FilterPath
    {
        get => _instance.Value._filterPath.Text;
    }

    public static string FilterHideMerges
    {
        get => _instance.Value._filterHideMerges.Text;
    }

    public static string FilterFirstParent
    {
        get => _instance.Value._filterFirstParent.Text;
    }

    public static string FilterCurrentBranchOnly
    {
        get => _instance.Value._filterCurrentBranchOnly.Text;
    }

    public static string FilterReflog
    {
        get => _instance.Value._filterReflog.Text;
    }

    public static string FilterSimplifyByDecoration
    {
        get => _instance.Value._filterSimplifyByDecoration.Text;
    }

    public static string CopyMenu
    {
        get => _instance.Value._copyMenu.Text;
    }

    public static string CopyFullHashMenu
    {
        get => _instance.Value._copyFullHashMenu.Text;
    }

    public static string CopyShortHashMenu
    {
        get => _instance.Value._copyShortHashMenu.Text;
    }

    public static string CopySubjectMenu
    {
        get => _instance.Value._copySubjectMenu.Text;
    }

    public static string CopyHashAndSubjectMenu
    {
        get => _instance.Value._copyHashAndSubjectMenu.Text;
    }

    public static string CopyAuthorMenu
    {
        get => _instance.Value._copyAuthorMenu.Text;
    }

    public static string CompareToHeadMenu
    {
        get => _instance.Value._compareToHeadMenu.Text;
    }

    public static string StashStagedMenu
    {
        get => _instance.Value._stashStagedMenu.Text;
    }

    public static string CopyPathMenu
    {
        get => _instance.Value._copyPathMenu.Text;
    }

    public static string CopyFullPathMenu
    {
        get => _instance.Value._copyFullPathMenu.Text;
    }

    public static string OpenFileMenu
    {
        get => _instance.Value._openFileMenu.Text;
    }

    public static string ShowInFolderMenu
    {
        get => _instance.Value._showInFolderMenu.Text;
    }

    public static string InteractiveRebaseTitle
    {
        get => _instance.Value._interactiveRebaseTitle.Text;
    }

    public static string RebaseTodoFirstCannotSquash
    {
        get => _instance.Value._rebaseTodoFirstCannotSquash.Text;
    }

    public static string MoveUp
    {
        get => _instance.Value._moveUp.Text;
    }

    public static string MoveDown
    {
        get => _instance.Value._moveDown.Text;
    }

    public static string StartRebase
    {
        get => _instance.Value._startRebase.Text;
    }

    public static string FileTree
    {
        get => _instance.Value._fileTree.Text;
    }

    public static string ShowInFileTree
    {
        get => _instance.Value._showInFileTree.Text;
    }

    public static string CommitFiles
    {
        get => _instance.Value._commitFiles.Text;
    }

    public static string WorkingTree
    {
        get => _instance.Value._workingTree.Text;
    }

    public static string View
    {
        get => _instance.Value._view.Text;
    }

    public static string LightTheme
    {
        get => _instance.Value._lightTheme.Text;
    }

    public static string DarkTheme
    {
        get => _instance.Value._darkTheme.Text;
    }

    public static string MergeInProgress
    {
        get => _instance.Value._mergeInProgress.Text;
    }

    public static string RebaseInProgress
    {
        get => _instance.Value._rebaseInProgress.Text;
    }

    /// <summary>
    ///     Gets the message shown while a cherry-pick operation is in progress.
    /// </summary>
    public static string CherryPickInProgress
    {
        get => _instance.Value._cherryPickInProgress.Text;
    }

    /// <summary>
    ///     Gets the message shown while a revert operation is in progress.
    /// </summary>
    public static string RevertInProgress
    {
        get => _instance.Value._revertInProgress.Text;
    }

    public static string PatchInProgress
    {
        get => _instance.Value._patchInProgress.Text;
    }

    public static string BisectInProgress
    {
        get => _instance.Value._bisectInProgress.Text;
    }

    public static string BisectMenu
    {
        get => _instance.Value._bisectMenu.Text;
    }

    public static string BisectStartMenu
    {
        get => _instance.Value._bisectStartMenu.Text;
    }

    public static string BisectGoodCurrentMenu
    {
        get => _instance.Value._bisectGoodCurrentMenu.Text;
    }

    public static string BisectBadCurrentMenu
    {
        get => _instance.Value._bisectBadCurrentMenu.Text;
    }

    public static string BisectSkipCurrentMenu
    {
        get => _instance.Value._bisectSkipCurrentMenu.Text;
    }

    public static string BisectStopMenu
    {
        get => _instance.Value._bisectStopMenu.Text;
    }

    public static string BisectGoodSelectedMenu
    {
        get => _instance.Value._bisectGoodSelectedMenu.Text;
    }

    public static string BisectBadSelectedMenu
    {
        get => _instance.Value._bisectBadSelectedMenu.Text;
    }

    public static string BisectSkipSelectedMenu
    {
        get => _instance.Value._bisectSkipSelectedMenu.Text;
    }

    public static string UnresolvedConflicts
    {
        get => _instance.Value._unresolvedConflicts.Text;
    }

    public static string EnterBranchNameError
    {
        get => _instance.Value._enterBranchNameError.Text;
    }

    public static string InvalidBranchNameError
    {
        get => _instance.Value._invalidBranchNameError.Text;
    }

    public static string CheckoutBranchMenu
    {
        get => _instance.Value._checkoutBranchMenu.Text;
    }

    public static string CheckoutBranchMergeChangesMenu
    {
        get => _instance.Value._checkoutBranchMergeChangesMenu.Text;
    }

    public static string CheckoutBranchStashChangesMenu
    {
        get => _instance.Value._checkoutBranchStashChangesMenu.Text;
    }

    public static string CheckoutBranchDiscardChangesMenu
    {
        get => _instance.Value._checkoutBranchDiscardChangesMenu.Text;
    }

    public static string ConfirmCheckoutDiscardChanges
    {
        get => _instance.Value._confirmCheckoutDiscardChanges.Text;
    }

    public static string ConfirmReapplyStashedChanges
    {
        get => _instance.Value._confirmReapplyStashedChanges.Text;
    }

    public static string CheckoutFailedChangesStashed
    {
        get => _instance.Value._checkoutFailedChangesStashed.Text;
    }

    public static string CheckoutRevisionMenu
    {
        get => _instance.Value._checkoutRevisionMenu.Text;
    }

    public static string CreateBranchMenu
    {
        get => _instance.Value._createBranchMenu.Text;
    }

    public static string CreateBranchWithoutCheckoutMenu
    {
        get => _instance.Value._createBranchWithoutCheckoutMenu.Text;
    }

    public static string CreateOrphanBranchMenu
    {
        get => _instance.Value._createOrphanBranchMenu.Text;
    }

    public static string RenameBranchMenu
    {
        get => _instance.Value._renameBranchMenu.Text;
    }

    public static string DeleteBranchMenu
    {
        get => _instance.Value._deleteBranchMenu.Text;
    }

    public static string DeleteRemoteBranchMenu
    {
        get => _instance.Value._deleteRemoteBranchMenu.Text;
    }

    public static string ForceDeleteBranchMenu
    {
        get => _instance.Value._forceDeleteBranchMenu.Text;
    }

    public static string BranchNamePrompt
    {
        get => _instance.Value._branchNamePrompt.Text;
    }

    public static string ConfirmDeleteBranch
    {
        get => _instance.Value._confirmDeleteBranch.Text;
    }

    public static string ConfirmDeleteRemoteBranch
    {
        get => _instance.Value._confirmDeleteRemoteBranch.Text;
    }

    public static string ConfirmDeleteLocalTrackingBranch
    {
        get => _instance.Value._confirmDeleteLocalTrackingBranch.Text;
    }

    public static string ConfirmForceDeleteBranch
    {
        get => _instance.Value._confirmForceDeleteBranch.Text;
    }

    public static string BranchCheckedOutInWorktree
    {
        get => _instance.Value._branchCheckedOutInWorktree.Text;
    }

    public static string CreateTagMenu
    {
        get => _instance.Value._createTagMenu.Text;
    }

    public static string DeleteTagMenu
    {
        get => _instance.Value._deleteTagMenu.Text;
    }

    public static string TagOptionsTitle
    {
        get => _instance.Value._tagOptionsTitle.Text;
    }

    public static string TagNamePrompt
    {
        get => _instance.Value._tagNamePrompt.Text;
    }

    public static string AnnotatedTagOption
    {
        get => _instance.Value._annotatedTagOption.Text;
    }

    public static string TagMessagePrompt
    {
        get => _instance.Value._tagMessagePrompt.Text;
    }

    public static string EnterTagNameError
    {
        get => _instance.Value._enterTagNameError.Text;
    }

    public static string InvalidTagNameError
    {
        get => _instance.Value._invalidTagNameError.Text;
    }

    public static string TagAlreadyExistsError
    {
        get => _instance.Value._tagAlreadyExistsError.Text;
    }

    public static string TagRevisionRequiredError
    {
        get => _instance.Value._tagRevisionRequiredError.Text;
    }

    public static string TagMessageRequiredError
    {
        get => _instance.Value._tagMessageRequiredError.Text;
    }

    public static string ConfirmDeleteTag
    {
        get => _instance.Value._confirmDeleteTag.Text;
    }

    public static string NoRemoteConfiguredError
    {
        get => _instance.Value._noRemoteConfiguredError.Text;
    }

    public static string DetachedHeadPushError
    {
        get => _instance.Value._detachedHeadPushError.Text;
    }

    public static string PullMergeMenu
    {
        get => _instance.Value._pullMergeMenu.Text;
    }

    public static string PullRebaseMenu
    {
        get => _instance.Value._pullRebaseMenu.Text;
    }

    public static string PushMenu
    {
        get => _instance.Value._pushMenu.Text;
    }

    public static string ForcePushMenu
    {
        get => _instance.Value._forcePushMenu.Text;
    }

    public static string ConfirmForcePush
    {
        get => _instance.Value._confirmForcePush.Text;
    }

    public static string RemoteManagementMenu
    {
        get => _instance.Value._remoteManagementMenu.Text;
    }

    public static string RemoteManagementTitle
    {
        get => _instance.Value._remoteManagementTitle.Text;
    }

    public static string RemoteName
    {
        get => _instance.Value._remoteName.Text;
    }

    public static string FetchUrl
    {
        get => _instance.Value._fetchUrl.Text;
    }

    public static string PushUrl
    {
        get => _instance.Value._pushUrl.Text;
    }

    public static string AddRemote
    {
        get => _instance.Value._addRemote.Text;
    }

    public static string SaveRemote
    {
        get => _instance.Value._saveRemote.Text;
    }

    public static string DeleteRemote
    {
        get => _instance.Value._deleteRemote.Text;
    }

    public static string ActivateRemote
    {
        get => _instance.Value._activateRemote.Text;
    }

    public static string DeactivateRemote
    {
        get => _instance.Value._deactivateRemote.Text;
    }

    public static string RemoteInactive
    {
        get => _instance.Value._remoteInactive.Text;
    }

    public static string RemoteNameRequiredError
    {
        get => _instance.Value._remoteNameRequiredError.Text;
    }

    public static string RemoteUrlRequiredError
    {
        get => _instance.Value._remoteUrlRequiredError.Text;
    }

    public static string RemoteAlreadyExistsError
    {
        get => _instance.Value._remoteAlreadyExistsError.Text;
    }

    public static string ConfirmDeleteRemote
    {
        get => _instance.Value._confirmDeleteRemote.Text;
    }

    public static string FileHistory
    {
        get => _instance.Value._fileHistory.Text;
    }

    public static string SparseDescription
    {
        get => _instance.Value._sparseDescription.Text;
    }

    public static string SparseDirectories
    {
        get => _instance.Value._sparseDirectories.Text;
    }

    public static string SparseDisable
    {
        get => _instance.Value._sparseDisable.Text;
    }

    public static string SparseDisableConfirm
    {
        get => _instance.Value._sparseDisableConfirm.Text;
    }

    public static string SparseDisabled
    {
        get => _instance.Value._sparseDisabled.Text;
    }

    public static string SparseEnable
    {
        get => _instance.Value._sparseEnable.Text;
    }

    public static string SparseEnableConfirm
    {
        get => _instance.Value._sparseEnableConfirm.Text;
    }

    public static string SparseEnabled
    {
        get => _instance.Value._sparseEnabled.Text;
    }

    public static string SparseInvalidDirectories
    {
        get => _instance.Value._sparseInvalidDirectories.Text;
    }

    public static string SparseOperationError
    {
        get => _instance.Value._sparseOperationError.Text;
    }

    public static string SparseReadError
    {
        get => _instance.Value._sparseReadError.Text;
    }

    public static string SparseRefresh
    {
        get => _instance.Value._sparseRefresh.Text;
    }

    public static string SparseRefreshAfterFailure
    {
        get => _instance.Value._sparseRefreshAfterFailure.Text;
    }

    public static string SparseStateChanged
    {
        get => _instance.Value._sparseStateChanged.Text;
    }

    public static string SparseTitle
    {
        get => _instance.Value._sparseTitle.Text;
    }

    public static string SparseUnknown
    {
        get => _instance.Value._sparseUnknown.Text;
    }

    public static string AboutClipboardUnavailable
    {
        get => _instance.Value._aboutClipboardUnavailable.Text;
    }

    public static string AboutCopied
    {
        get => _instance.Value._aboutCopied.Text;
    }

    public static string AboutCopyEnvironment
    {
        get => _instance.Value._aboutCopyEnvironment.Text;
    }

    public static string AboutCopyFailed
    {
        get => _instance.Value._aboutCopyFailed.Text;
    }

    public static string AboutGitVersion
    {
        get => _instance.Value._aboutGitVersion.Text;
    }

    public static string AboutGitVersionFailed
    {
        get => _instance.Value._aboutGitVersionFailed.Text;
    }

    public static string AboutOperatingSystem
    {
        get => _instance.Value._aboutOperatingSystem.Text;
    }

    public static string AboutTitle
    {
        get => _instance.Value._aboutTitle.Text;
    }

    public static string ChangeLogTitle
    {
        get => _instance.Value._changeLogTitle.Text;
    }

    public static string DonateOpenFailed
    {
        get => _instance.Value._donateOpenFailed.Text;
    }

    public static string DonateTitle
    {
        get => _instance.Value._donateTitle.Text;
    }

    public static string FilePreviewFailed
    {
        get => _instance.Value._filePreviewFailed.Text;
    }

    public static string PreviousHunk
    {
        get => _instance.Value._previousHunk.Text;
    }

    public static string NextHunk
    {
        get => _instance.Value._nextHunk.Text;
    }

    public static string SearchRepositoryObjects
    {
        get => _instance.Value._searchRepositoryObjects.Text;
    }

    public static string SearchRevisionFiles
    {
        get => _instance.Value._searchRevisionFiles.Text;
    }

    public static string UnhandledErrorTitle
    {
        get => _instance.Value._unhandledErrorTitle.Text;
    }

    public static string UnhandledErrorWarning
    {
        get => _instance.Value._unhandledErrorWarning.Text;
    }

    public static string UnhandledErrorCopied
    {
        get => _instance.Value._unhandledErrorCopied.Text;
    }

    public static string UnhandledErrorCopyFailed
    {
        get => _instance.Value._unhandledErrorCopyFailed.Text;
    }

    public static string BlameFile
    {
        get => _instance.Value._blameFile.Text;
    }

    public static string BlameCopyWarning
    {
        get => _instance.Value._blameCopyWarning.Text;
    }

    public static string BlameDetectInAll
    {
        get => _instance.Value._blameDetectInAll.Text;
    }

    public static string BlameDetectInFile
    {
        get => _instance.Value._blameDetectInFile.Text;
    }

    public static string BlameIgnoreWhitespace
    {
        get => _instance.Value._blameIgnoreWhitespace.Text;
    }

    public static string FileHistoryWindowTitle
    {
        get => _instance.Value._fileHistoryWindowTitle.Text;
    }

    public static string FileHistoryLoaded
    {
        get => _instance.Value._fileHistoryLoaded.Text;
    }

    public static string AutostashRevision
    {
        get => _instance.Value._autostashRevision.Text;
    }

    public static string BlameSelectedRevision
    {
        get => _instance.Value._blameSelectedRevision.Text;
    }

    public static string BlameLoaded
    {
        get => _instance.Value._blameLoaded.Text;
    }

    public static string DiffSelectedRevision
    {
        get => _instance.Value._diffSelectedRevision.Text;
    }

    public static string DiffLoaded
    {
        get => _instance.Value._diffLoaded.Text;
    }

    public static string RevisionFilterWatermark
    {
        get => _instance.Value._revisionFilterWatermark.Text;
    }

    public static string RevisionFilterMessage
    {
        get => _instance.Value._revisionFilterMessage.Text;
    }

    public static string RevisionFilterAuthor
    {
        get => _instance.Value._revisionFilterAuthor.Text;
    }

    public static string RevisionFilterCommitter
    {
        get => _instance.Value._revisionFilterCommitter.Text;
    }

    public static string ApplyFilter
    {
        get => _instance.Value._applyFilter.Text;
    }

    public static string ClearFilter
    {
        get => _instance.Value._clearFilter.Text;
    }

    public static string NothingToStashError
    {
        get => _instance.Value._nothingToStashError.Text;
    }

    public static string StashChangesMenu
    {
        get => _instance.Value._stashChangesMenu.Text;
    }

    public static string StashManagerMenu
    {
        get => _instance.Value._stashManagerMenu.Text;
    }

    public static string StashManagerTitle
    {
        get => _instance.Value._stashManagerTitle.Text;
    }

    public static string StashClearButton
    {
        get => _instance.Value._stashClearButton.Text;
    }

    public static string ConfirmStashClear
    {
        get => _instance.Value._confirmStashClear.Text;
    }

    public static string StashOptionsMenu
    {
        get => _instance.Value._stashOptionsMenu.Text;
    }

    public static string StashOptionsTitle
    {
        get => _instance.Value._stashOptionsTitle.Text;
    }

    public static string IncludeUntrackedFilesInStash
    {
        get => _instance.Value._includeUntrackedFilesInStash.Text;
    }

    public static string KeepIndexWhenStashing
    {
        get => _instance.Value._keepIndexWhenStashing.Text;
    }

    public static string OfferResolveStashConflicts
    {
        get => _instance.Value._offerResolveStashConflicts.Text;
    }

    public static string StashMessagePrompt
    {
        get => _instance.Value._stashMessagePrompt.Text;
    }

    public static string SaveStashOptions
    {
        get => _instance.Value._saveStashOptions.Text;
    }

    public static string StashApplyMenu
    {
        get => _instance.Value._stashApplyMenu.Text;
    }

    public static string StashPopMenu
    {
        get => _instance.Value._stashPopMenu.Text;
    }

    public static string StashDropMenu
    {
        get => _instance.Value._stashDropMenu.Text;
    }

    public static string ConfirmStashDrop
    {
        get => _instance.Value._confirmStashDrop.Text;
    }

    public static string DiscardSelectedFiles
    {
        get => _instance.Value._discardSelectedFiles.Text;
    }

    public static string ResetAllChangesMenu
    {
        get => _instance.Value._resetAllChangesMenu.Text;
    }

    public static string ConfirmDiscardChanges
    {
        get => _instance.Value._confirmDiscardChanges.Text;
    }

    public static string ConfirmDiscardChangesAndDelete
    {
        get => _instance.Value._confirmDiscardChangesAndDelete.Text;
    }

    public static string ConfirmResetAllChanges
    {
        get => _instance.Value._confirmResetAllChanges.Text;
    }

    public static string UndoLastCommitMenu
    {
        get => _instance.Value._undoLastCommitMenu.Text;
    }

    public static string UndoLastCommitConfirmation
    {
        get => _instance.Value._undoLastCommitConfirmation.Text;
    }

    public static string UndoLastCommitCaption
    {
        get => _instance.Value._undoLastCommitCaption.Text;
    }

    public static string ResetCurrentBranchToRevisionMenu
    {
        get => _instance.Value._resetCurrentBranchToRevisionMenu.Text;
    }

    public static string ResetOtherBranchMenu
    {
        get => _instance.Value._resetOtherBranchMenu.Text;
    }

    public static string ResetOtherBranchDestination
    {
        get => _instance.Value._resetOtherBranchDestination.Text;
    }

    public static string ResetOtherBranchNone
    {
        get => _instance.Value._resetOtherBranchNone.Text;
    }

    public static string ResetOtherBranchChanged
    {
        get => _instance.Value._resetOtherBranchChanged.Text;
    }

    public static string ResetOtherBranchConfirmation
    {
        get => _instance.Value._resetOtherBranchConfirmation.Text;
    }

    public static string ResetFileToFirstParentMenu
    {
        get => _instance.Value._resetFileToFirstParentMenu.Text;
    }

    public static string ResetFileToSelectedRevisionMenu
    {
        get => _instance.Value._resetFileToSelectedRevisionMenu.Text;
    }

    public static string ResetSoftToRevisionMenu
    {
        get => _instance.Value._resetSoftToRevisionMenu.Text;
    }

    public static string ResetMixedToRevisionMenu
    {
        get => _instance.Value._resetMixedToRevisionMenu.Text;
    }

    public static string ResetKeepToRevisionMenu
    {
        get => _instance.Value._resetKeepToRevisionMenu.Text;
    }

    public static string ResetMergeToRevisionMenu
    {
        get => _instance.Value._resetMergeToRevisionMenu.Text;
    }

    public static string ResetHardToRevisionMenu
    {
        get => _instance.Value._resetHardToRevisionMenu.Text;
    }

    public static string ConfirmHardResetToRevision
    {
        get => _instance.Value._confirmHardResetToRevision.Text;
    }

    public static string ResetHardToRevisionTitle
    {
        get => _instance.Value._resetHardToRevisionTitle.Text;
    }

    public static string CherryPickMenu
    {
        get => _instance.Value._cherryPickMenu.Text;
    }

    public static string RevertCommitMenu
    {
        get => _instance.Value._revertCommitMenu.Text;
    }

    public static string MainlineParentPromptTitle
    {
        get => _instance.Value._mainlineParentPromptTitle.Text;
    }

    public static string MainlineParentPrompt
    {
        get => _instance.Value._mainlineParentPrompt.Text;
    }

    public static string InvalidMainlineParentError
    {
        get => _instance.Value._invalidMainlineParentError.Text;
    }

    public static string MergeBranchMenu
    {
        get => _instance.Value._mergeBranchMenu.Text;
    }

    public static string ResolveMergeConflicts
    {
        get => _instance.Value._resolveMergeConflicts.Text;
    }

    public static string OpenMergeTool
    {
        get => _instance.Value._openMergeTool.Text;
    }

    public static string StageConflictResolution
    {
        get => _instance.Value._stageConflictResolution.Text;
    }

    public static string UseOursResolution
    {
        get => _instance.Value._useOursResolution.Text;
    }

    public static string UseTheirsResolution
    {
        get => _instance.Value._useTheirsResolution.Text;
    }

    public static string ContinueAfterResolution
    {
        get => _instance.Value._continueAfterResolution.Text;
    }

    public static string MergeStrategyLabel
    {
        get => _instance.Value._mergeStrategyLabel.Text;
    }

    public static string MergeStrategyDefault
    {
        get => _instance.Value._mergeStrategyDefault.Text;
    }

    public static string MergeMessageLabel
    {
        get => _instance.Value._mergeMessageLabel.Text;
    }

    public static string MergeMessageHint
    {
        get => _instance.Value._mergeMessageHint.Text;
    }

    public static string RefreshConflicts
    {
        get => _instance.Value._refreshConflicts.Text;
    }

    public static string MergeOptionsTitle
    {
        get => _instance.Value._mergeOptionsTitle.Text;
    }

    public static string MergeOptionsBranchPrompt
    {
        get => _instance.Value._mergeOptionsBranchPrompt.Text;
    }

    public static string MergeAllowFastForward
    {
        get => _instance.Value._mergeAllowFastForward.Text;
    }

    public static string MergeSquash
    {
        get => _instance.Value._mergeSquash.Text;
    }

    public static string MergeNoCommit
    {
        get => _instance.Value._mergeNoCommit.Text;
    }

    public static string MergeAllowUnrelatedHistories
    {
        get => _instance.Value._mergeAllowUnrelatedHistories.Text;
    }

    public static string MergeExecute
    {
        get => _instance.Value._mergeExecute.Text;
    }

    public static string RebaseOntoMenu
    {
        get => _instance.Value._rebaseOntoMenu.Text;
    }

    public static string RebaseOptionsTitle
    {
        get => _instance.Value._rebaseOptionsTitle.Text;
    }

    public static string RebaseOptionsBranchPrompt
    {
        get => _instance.Value._rebaseOptionsBranchPrompt.Text;
    }

    public static string RebaseInteractive
    {
        get => _instance.Value._rebaseInteractive.Text;
    }

    public static string RebaseCommitterDateIsAuthorDate
    {
        get => _instance.Value._rebaseCommitterDateIsAuthorDate.Text;
    }

    public static string RebaseIgnoreDate
    {
        get => _instance.Value._rebaseIgnoreDate.Text;
    }

    public static string RebasePreserveMerges
    {
        get => _instance.Value._rebasePreserveMerges.Text;
    }

    public static string RebaseAutosquash
    {
        get => _instance.Value._rebaseAutosquash.Text;
    }

    public static string RebaseSpecificRange
    {
        get => _instance.Value._rebaseSpecificRange.Text;
    }

    public static string RebaseRangeUpstreamPrompt
    {
        get => _instance.Value._rebaseRangeUpstreamPrompt.Text;
    }

    public static string RebaseRangeUpstreamRequired
    {
        get => _instance.Value._rebaseRangeUpstreamRequired.Text;
    }

    public static string RebaseAutoStash
    {
        get => _instance.Value._rebaseAutoStash.Text;
    }

    public static string RebaseExecute
    {
        get => _instance.Value._rebaseExecute.Text;
    }

    public static string EditRebaseTodo
    {
        get => _instance.Value._editRebaseTodo.Text;
    }

    public static string RebaseDetachedHeadError
    {
        get => _instance.Value._rebaseDetachedHeadError.Text;
    }

    public static string RebaseTargetRequired
    {
        get => _instance.Value._rebaseTargetRequired.Text;
    }

    public static string RebaseSameBranchError
    {
        get => _instance.Value._rebaseSameBranchError.Text;
    }

    public static string RebaseOperationInProgressError
    {
        get => _instance.Value._rebaseOperationInProgressError.Text;
    }

    public static string GoToCommitMenu
    {
        get => _instance.Value._goToCommitMenu.Text;
    }

    public static string GoToCommitPrompt
    {
        get => _instance.Value._goToCommitPrompt.Text;
    }

    public static string GoToCommitNotLoaded
    {
        get => _instance.Value._goToCommitNotLoaded.Text;
    }

    public static string GoToSuperprojectMenu
    {
        get => _instance.Value._goToSuperprojectMenu.Text;
    }

    public static string CompareRevisionsMenu
    {
        get => _instance.Value._compareRevisionsMenu.Text;
    }

    public static string CompareRevisionsWindowTitle
    {
        get => _instance.Value._compareRevisionsWindowTitle.Text;
    }

    public static string CompareRevisionsFileCount
    {
        get => _instance.Value._compareRevisionsFileCount.Text;
    }

    public static string CommitMenu
    {
        get => _instance.Value._commitMenu.Text;
    }

    public static string CommitButton
    {
        get => _instance.Value._commitButton.Text;
    }

    public static string CommitMessageWatermark
    {
        get => _instance.Value._commitMessageWatermark.Text;
    }

    public static string CommitMessageHistory
    {
        get => _instance.Value._commitMessageHistory.Text;
    }

    public static string CommitTemplates
    {
        get => _instance.Value._commitTemplates.Text;
    }

    public static string CommitTemplateName
    {
        get => _instance.Value._commitTemplateName.Text;
    }

    public static string CommitTemplateText
    {
        get => _instance.Value._commitTemplateText.Text;
    }

    public static string CommitTemplateRegex
    {
        get => _instance.Value._commitTemplateRegex.Text;
    }

    public static string CommitTemplateRegexHint
    {
        get => _instance.Value._commitTemplateRegexHint.Text;
    }

    public static string GitCommitTemplate
    {
        get => _instance.Value._gitCommitTemplate.Text;
    }

    public static string CommitAuthor
    {
        get => _instance.Value._commitAuthor.Text;
    }

    public static string CommitGpgSigning
    {
        get => _instance.Value._commitGpgSigning.Text;
    }

    public static string SignatureTab
    {
        get => _instance.Value._signatureTab.Text;
    }

    public static string SignatureNone
    {
        get => _instance.Value._signatureNone.Text;
    }

    public static string SignatureGood
    {
        get => _instance.Value._signatureGood.Text;
    }

    public static string SignatureUnknownTrust
    {
        get => _instance.Value._signatureUnknownTrust.Text;
    }

    public static string SignatureBad
    {
        get => _instance.Value._signatureBad.Text;
    }

    public static string SignatureUnverifiable
    {
        get => _instance.Value._signatureUnverifiable.Text;
    }

    public static string SignatureVerificationFailed
    {
        get => _instance.Value._signatureVerificationFailed.Text;
    }

    public static string SignatureExpired
    {
        get => _instance.Value._signatureExpired.Text;
    }

    public static string SignatureKeyExpired
    {
        get => _instance.Value._signatureKeyExpired.Text;
    }

    public static string SignatureKeyRevoked
    {
        get => _instance.Value._signatureKeyRevoked.Text;
    }

    public static string CommitGpgDefault
    {
        get => _instance.Value._commitGpgDefault.Text;
    }

    public static string CommitGpgDisabled
    {
        get => _instance.Value._commitGpgDisabled.Text;
    }

    public static string CommitGpgDefaultKey
    {
        get => _instance.Value._commitGpgDefaultKey.Text;
    }

    public static string CommitGpgSpecificKey
    {
        get => _instance.Value._commitGpgSpecificKey.Text;
    }

    public static string CommitGpgKeyId
    {
        get => _instance.Value._commitGpgKeyId.Text;
    }

    public static string WorkingTreeStatusSummary
    {
        get => _instance.Value._workingTreeStatusSummary.Text;
    }

    public static string CommitResetAuthor
    {
        get => _instance.Value._commitResetAuthor.Text;
    }

    public static string AmendCommitConfirmation
    {
        get => _instance.Value._amendCommitConfirmation.Text;
    }

    public static string AmendCommitCaption
    {
        get => _instance.Value._amendCommitCaption.Text;
    }

    public static string CommitAndPush
    {
        get => _instance.Value._commitAndPush.Text;
    }

    public static string CommitValidationCaption
    {
        get => _instance.Value._commitValidationCaption.Text;
    }

    public static string CommitMsgFirstLineInvalid
    {
        get => _instance.Value._commitMsgFirstLineInvalid.Text;
    }

    public static string CommitMsgLineInvalid
    {
        get => _instance.Value._commitMsgLineInvalid.Text;
    }

    public static string CommitMsgSecondLineNotEmpty
    {
        get => _instance.Value._commitMsgSecondLineNotEmpty.Text;
    }

    public static string CommitMsgRegExNotMatched
    {
        get => _instance.Value._commitMsgRegExNotMatched.Text;
    }

    public static string AmendCommitOption
    {
        get => _instance.Value._amendCommitOption.Text;
    }

    public static string SignOffCommitOption
    {
        get => _instance.Value._signOffCommitOption.Text;
    }

    public static string NoVerifyCommitOption
    {
        get => _instance.Value._noVerifyCommitOption.Text;
    }

    public static string EnterCommitMessageError
    {
        get => _instance.Value._enterCommitMessageError.Text;
    }

    public static string NoStagedChangesError
    {
        get => _instance.Value._noStagedChangesError.Text;
    }

    public static string UnrecognizedConflictOperation
    {
        get => _instance.Value._unrecognizedConflictOperation.Text;
    }

    public static string UnrecognizedOperationInProgress
    {
        get => _instance.Value._unrecognizedOperationInProgress.Text;
    }

    public static string RecoveryActionStateChanged
    {
        get => _instance.Value._recoveryActionStateChanged.Text;
    }

    public static string ContinueRebase
    {
        get => _instance.Value._continueRebase.Text;
    }

    public static string SkipRebase
    {
        get => _instance.Value._skipRebase.Text;
    }

    public static string AbortRebase
    {
        get => _instance.Value._abortRebase.Text;
    }

    public static string AbortMerge
    {
        get => _instance.Value._abortMerge.Text;
    }

    /// <summary>
    ///     Gets the label for aborting a cherry-pick or revert operation.
    /// </summary>
    public static string AbortOperation
    {
        get => _instance.Value._abortOperation.Text;
    }

    public static string AbortPatch
    {
        get => _instance.Value._abortPatch.Text;
    }

    public static string ResetSelectedLines
    {
        get => _instance.Value._resetSelectedLines.Text;
    }

    public static string ResetSelectedLinesConfirmation
    {
        get => _instance.Value._resetSelectedLinesConfirmation.Text;
    }

    public static string ResetChangesCaption
    {
        get => _instance.Value._resetChangesCaption.Text;
    }

    public static string Inactive
    {
        get => _instance.Value._rotInactive.Text;
    }

    public static string Arguments
    {
        get => _instance.Value._argumentsText.Text;
    }

    public static string Command
    {
        get => _instance.Value._commandText.Text;
    }

    public static string ExitCode
    {
        get => _instance.Value._exitCodeText.Text;
    }

    public static string WorkingDirectory
    {
        get => _instance.Value._workingDirectoryText.Text;
    }

    public static string ReportBug
    {
        get => _instance.Value._reportBugText.Text;
    }

    public static string ReportIssueDescription
    {
        get => _instance.Value._reportIssueDescription.Text;
    }

    public static string ExternalErrorDescription
    {
        get => _instance.Value._externalErrorDescription.Text;
    }

    public static string RemoteInError
    {
        get => _instance.Value._remoteInError.Text;
    }

    public static string NoChanges
    {
        get => _instance.Value._noChanges.Text;
    }

    public static string SettingsTypeToFind
    {
        get => _instance.Value._settingsTypeToFind.Text;
    }

    public static string StashDropConfirmTitle
    {
        get => _instance.Value._stashDropConfirmTitle.Text;
    }

    public static string CannotBeUndone
    {
        get => _instance.Value._cannotBeUndone.Text;
    }

    public static string AreYouSure
    {
        get => _instance.Value._areYouSure.Text;
    }

    public static string SwitchWorktreeConfirmation
    {
        get => _instance.Value._switchWorktreeConfirmation.Text;
    }

    public static string SwitchWorktreeCaption
    {
        get => _instance.Value._switchWorktreeCaption.Text;
    }

    public static string DeleteWorktreeConfirmation
    {
        get => _instance.Value._deleteWorktreeConfirmation.Text;
    }

    public static string DeleteWorktreeCaption
    {
        get => _instance.Value._deleteWorktreeCaption.Text;
    }

    public static string DeleteWorktreeFailed
    {
        get => _instance.Value._deleteWorktreeFailed.Text;
    }

    public static string DeleteMainWorktreeRefused
    {
        get => _instance.Value._deleteMainWorktreeRefused.Text;
    }

    public static string CreateWorktree
    {
        get => _instance.Value._createWorktree.Text;
    }

    public static string PruneWorktrees
    {
        get => _instance.Value._pruneWorktrees.Text;
    }

    public static string ManageWorktrees
    {
        get => _instance.Value._manageWorktrees.Text;
    }

    public static string WorktreeDirectoryNotFound
    {
        get => _instance.Value._worktreeDirectoryNotFound.Text;
    }

    public static string NonexistingGitRevision
    {
        get => _instance.Value._nonexistingGitRevision.Text;
    }

    public static string IgnoringReference
    {
        get => _instance.Value._ignoringReference.Text;
    }

    public static string GitSecurityError
    {
        get => _instance.Value._gitSecurityError.Text;
    }

    public static string GitDubiousOwnershipHeader
    {
        get => _instance.Value._gitDubiousOwnershipHeader.Text;
    }

    public static string GitDubiousOwnershipText
    {
        get => _instance.Value._gitDubiousOwnershipText.Text;
    }

    public static string GitDubiousOwnershipTrustRepository
    {
        get => _instance.Value._gitDubiousOwnershipTrustRepository.Text;
    }

    public static string GitDubiousOwnershipOpenRepositoryFolder
    {
        get => _instance.Value._gitDubiousOwnershipOpenRepositoryFolder.Text;
    }

    public static string GitDubiousOwnershipSeeGitCommandOutput
    {
        get => _instance.Value._gitDubiousOwnershipSeeGitCommandOutput.Text;
    }

    public static string GitDubiousOwnershipHideGitCommandOutput
    {
        get => _instance.Value._gitDubiousOwnershipHideGitCommandOutput.Text;
    }

    public static string SeeErrorMessage
    {
        get => _instance.Value._seeErrorMessage.Text;
    }

    public static string HideErrorMessage
    {
        get => _instance.Value._hideErrorMessage.Text;
    }

    public static string ReportIssue
    {
        get => _instance.Value._reportIssue.Text;
    }

    public static string ReportReproducedIssueDescription
    {
        get => _instance.Value._reportReproducedIssueDescription.Text;
    }

    public static string RestartApplication
    {
        get => _instance.Value._restartApplication.Text;
    }

    public static string RestartApplicationDescription
    {
        get => _instance.Value._restartApplicationDescription.Text;
    }

    public static string FailedToLoadAnAssembly
    {
        get => _instance.Value._failedToLoadAnAssembly.Text;
    }

    public static string FailedToLoadFileOrAssemblyFormat
    {
        get => _instance.Value._failedToLoadFileOrAssemblyFormat.Text;
    }

    public static string FailedToLoadFileOrAssemblyText
    {
        get => _instance.Value._failedToLoadFileOrAssemblyText.Text;
    }

    public static string NotConfigured
    {
        get => _instance.Value._notConfigured.Text;
    }

    public static string FailedToLoadPlugin
    {
        get => _instance.Value._failedToLoadPlugin.Text;
    }

    public static string FailedToLoadPluginPopupText
    {
        get => _instance.Value._failedToLoadPluginPopupText.Text;
    }

    public static void Reinitialize()
    {
        if (_instance.IsValueCreated)
        {
            _instance = new Lazy<TranslatedStrings>();
        }
    }

    #region Scripts

    private readonly TranslationString _scriptConfirmExecuteText = new("Do you want to execute script");
    private readonly TranslationString _scriptErrorCantFindText = new("Unable to find script");
    private readonly TranslationString _scriptErrorFailedToExecuteText = new("Failed to execute script");

    private readonly TranslationString _scriptErrorOptionWithoutRevisionGridText =
        new("option is only supported when invoked from the revision grid");

    private readonly TranslationString _scriptErrorOptionWithoutRevisionText =
        new("A valid revision is required to substitute the argument options");

    private readonly TranslationString _scriptText = new("Script");
    private readonly TranslationString _scriptUserInputCaption = new("User input for script '{0}'");
    private readonly TranslationString _scriptUserCanceledRun = new("Script not started.");

    public static string ScriptConfirmExecute
    {
        get => _instance.Value._scriptConfirmExecuteText.Text;
    }

    public static string ScriptErrorCantFind
    {
        get => _instance.Value._scriptErrorCantFindText.Text;
    }

    public static string ScriptErrorFailedToExecute
    {
        get => _instance.Value._scriptErrorFailedToExecuteText.Text;
    }

    public static string ScriptErrorOptionWithoutRevisionGridText
    {
        get => _instance.Value._scriptErrorOptionWithoutRevisionGridText.Text;
    }

    public static string ScriptErrorOptionWithoutRevisionText
    {
        get => _instance.Value._scriptErrorOptionWithoutRevisionText.Text;
    }

    public static string ScriptText
    {
        get => _instance.Value._scriptText.Text;
    }

    public static string ScriptUserInputCaption
    {
        get => _instance.Value._scriptUserInputCaption.Text;
    }

    public static string ScriptUserCanceledRun
    {
        get => _instance.Value._scriptUserCanceledRun.Text;
    }

    #endregion
}
