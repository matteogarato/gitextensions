using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

/// <summary>
///     An index flag that can be toggled for tracked working-tree files.
/// </summary>
public enum WorkingTreeFileFlag
{
    /// <summary>
    ///     Tells Git to avoid checking a tracked file for modifications.
    /// </summary>
    AssumeUnchanged,

    /// <summary>
    ///     Tells Git to keep a tracked file out of normal working-tree status checks.
    /// </summary>
    SkipWorktree
}

/// <summary>
///     Applies the Git index flags exposed by the working-tree file list.
/// </summary>
public static class IndexFileFlagsWorkflow
{
    /// <summary>
    ///     Filters out files that cannot have assume-unchanged or skip-worktree set.
    /// </summary>
    /// <param name="items">The selected working-tree items.</param>
    /// <returns>Tracked, non-submodule items.</returns>
    public static IReadOnlyList<GitItemStatus> GetEligibleFiles(IReadOnlyList<GitItemStatus> items)
    {
        return items.Where(item => item is { IsTracked: true, IsSubmodule: false }).ToArray();
    }

    /// <summary>
    ///     Applies an index flag to the eligible selected files.
    /// </summary>
    /// <param name="module">The repository.</param>
    /// <param name="items">The selected working-tree items.</param>
    /// <param name="flag">The index flag to change.</param>
    /// <param name="enabled"><see langword="true" /> to set the flag; otherwise, clear it.</param>
    /// <returns>Whether Git succeeded and any output from the Git command.</returns>
    public static (bool Succeeded, string Output) Apply(IGitModule module, IReadOnlyList<GitItemStatus> items,
        WorkingTreeFileFlag flag, bool enabled)
    {
        GitItemStatus[] eligibleFiles = [.. GetEligibleFiles(items)];
        if (eligibleFiles.Length == 0)
        {
            return (true, string.Empty);
        }

        return flag switch
        {
            WorkingTreeFileFlag.AssumeUnchanged => ApplyAssumeUnchanged(module, eligibleFiles, enabled),
            WorkingTreeFileFlag.SkipWorktree => ApplySkipWorktree(module, eligibleFiles, enabled),
            _ => throw new ArgumentOutOfRangeException(nameof(flag), flag, null)
        };
    }

    private static (bool Succeeded, string Output) ApplyAssumeUnchanged(IGitModule module,
        IReadOnlyList<GitItemStatus> items, bool enabled)
    {
        bool succeeded = module.AssumeUnchangedFiles(items, enabled, out string output);
        return (succeeded, output);
    }

    private static (bool Succeeded, string Output) ApplySkipWorktree(IGitModule module,
        IReadOnlyList<GitItemStatus> items, bool enabled)
    {
        bool succeeded = module.SkipWorktreeFiles(items, enabled, out string output);
        return (succeeded, output);
    }
}
