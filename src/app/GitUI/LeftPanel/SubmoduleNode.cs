using System.Diagnostics;
using GitCommands;
using GitCommands.Git;
using GitCommands.Submodules;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtUtils.GitUI;
using GitUI.Properties;
using GitUI.UserControls.RevisionGrid;
using Microsoft.VisualStudio.Threading;
using ResourceManager;

namespace GitUI.LeftPanel;

// Node representing a submodule
internal sealed class SubmoduleNode : Node
{
    public SubmoduleNode(Tree tree, SubmoduleInfo submoduleInfo, bool isCurrent,
        IReadOnlyList<GitItemStatus>? gitStatus, string localPath, string superPath)
        : base(tree)
    {
        Info = submoduleInfo;
        IsCurrent = isCurrent;
        GitStatus = gitStatus;
        LocalPath = localPath;
        SuperPath = superPath;

        // Extract submodule name and branch
        // e.g. Info.Text = "Externals/conemu-inside [no branch]"
        // Note that the branch portion won't be there if the user hasn't yet init'd + updated the submodule.
        string[] pathAndBranch = Info.Text.Split(Delimiters.Space, 2);
        Trace.Assert(pathAndBranch.Length >= 1);
        SubmoduleName = pathAndBranch[0].SubstringAfterLast('/'); // Remove path
        BranchText = pathAndBranch.Length == 2 ? " " + pathAndBranch[1] : "";
    }

    public SubmoduleInfo Info { get; set; }
    public bool IsCurrent { get; }
    public IReadOnlyList<GitItemStatus>? GitStatus { get; }
    public string LocalPath { get; }
    public string SuperPath { get; }
    public string SubmoduleName { get; }
    public string BranchText { get; }

    public void RefreshDetails()
    {
        ApplyStatus();
    }

    protected override string DisplayText()
    {
        return SubmoduleName + BranchText + Info.Detailed?.AddedAndRemovedText;
    }

    protected override string NodeName()
    {
        return SubmoduleName;
    }

    public void Open()
    {
        if (!Directory.Exists(Info.Path))
        {
            MessageBoxes.SubmoduleDirectoryDoesNotExist(null, Info.Path, Info.Text);
            return;
        }

        if (Info.Detailed?.RawStatus is not null)
        {
            UiCommands.BrowseRepo?.SetWorkingDir(Info.Path, ObjectId.WorkTreeId, Info.Detailed.RawStatus.OldCommit);
            return;
        }

        UiCommands.BrowseRepo?.SetWorkingDir(Info.Path);
    }

    public void LaunchGitExtensions()
    {
        if (!Directory.Exists(Info.Path))
        {
            MessageBoxes.SubmoduleDirectoryDoesNotExist(null, Info.Path, Info.Text);
            return;
        }

        ObjectId selected;
        ObjectId first;
        if (IsCurrent)
        {
            // Get the current (most likely) selections from the grid
            IReadOnlyList<GitRevision> revs = UiCommands.BrowseRepo?.GetSelectedRevisions() ?? [];
            selected = revs.Count > 0 ? revs[0].ObjectId : default;
            first = revs.Count > 1 ? revs[^1].ObjectId : default;
        }
        else
        {
            // Try select a "diff" from the expected commit to worktree for a submodule
            selected = ObjectId.WorkTreeId;
            first = Info?.Detailed?.RawStatus?.OldCommit ?? default;
        }

        GitUiCommands.LaunchBrowse(Info!.Path.EnsureTrailingPathSeparator(), selected, first);
    }

    internal override void OnSelected()
    {
        if (Tree.IgnoreSelectionChangedEvent)
        {
            return;
        }

        base.OnSelected();
    }

    internal override void OnDoubleClick()
    {
        if (IsCurrent)
        {
            // For the current module the module is already open, so launch a new instance
            LaunchGitExtensions();
        }
        else
        {
            Open();
        }
    }

    public override void ApplyStyle()
    {
        base.ApplyStyle();
        ApplyStatus(); // Note that status is applied also after the tree is created, when status is applied
    }

    protected override FontStyle GetFontStyle()
    {
        return base.GetFontStyle() | (IsCurrent ? FontStyle.Bold : FontStyle.Regular);
    }

    private void ApplyStatus()
    {
        TreeViewNode.ToolTipText = DisplayText();
        TreeViewNode.ImageKey = GetSubmoduleItemImage(Info?.Detailed);
        TreeViewNode.SelectedImageKey = TreeViewNode.ImageKey;

        return;

        // NOTE: Copied and adapted from FormBrowse.GetSubmoduleItemImage
        static string GetSubmoduleItemImage(DetailedSubmoduleInfo? details)
        {
            return (details?.Status, details?.IsDirty) switch
            {
                (SubmoduleStatus.FastForward, true) => nameof(Images.SubmoduleRevisionUpDirty),
                (SubmoduleStatus.FastForward, false) => nameof(Images.SubmoduleRevisionUp),
                (SubmoduleStatus.Rewind, true) => nameof(Images.SubmoduleRevisionDownDirty),
                (SubmoduleStatus.Rewind, false) => nameof(Images.SubmoduleRevisionDown),
                (SubmoduleStatus.NewerTime, true) => nameof(Images.SubmoduleRevisionSemiUpDirty),
                (SubmoduleStatus.NewerTime, false) => nameof(Images.SubmoduleRevisionSemiUp),
                (SubmoduleStatus.OlderTime, true) => nameof(Images.SubmoduleRevisionSemiDownDirty),
                (SubmoduleStatus.OlderTime, false) => nameof(Images.SubmoduleRevisionSemiDown),
                (_, true) => nameof(Images.SubmoduleDirty),
                (_, false) => nameof(Images.FileStatusModified),
                _ => nameof(Images.FolderSubmodule)
            };
        }
    }

    internal async Task SetStatusToolTipAsync(CancellationToken token)
    {
        await TaskScheduler.Default;
        string toolTip;
        if (Info.Detailed?.RawStatus is not null)
        {
            // Prefer submodule status, shows ahead/behind
            toolTip = SubmoduleResources.GetSubmoduleStatusText(
                new GitModule(UiCommands.GetRequiredService<IGitExecutorProvider>(), Info.Path),
                Info.Detailed.RawStatus,
                false,
                true);
        }
        else if (GitStatus is not null)
        {
            ArtificialCommitChangeCount changeCount = new();
            changeCount.Update(GitStatus);
            toolTip = changeCount.GetSummary();
        }
        else
        {
            toolTip = SubmoduleResources.GetSubmoduleText(
                new GitModule(UiCommands.GetRequiredService<IGitExecutorProvider>(), "."),
                Info.Path,
                "");
        }

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
        TreeViewNode.ToolTipText = toolTip;
    }
}
