using System.Text;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

/// <summary>
///     Discards working tree changes through the shared <see cref="IGitModule" /> reset operations,
///     as the WinForms reset-changes flow does.
/// </summary>
public static class ResetWorkflow
{
    /// <summary>
    ///     Only real commits can be reset to, not the artificial working tree and index revisions.
    /// </summary>
    public static bool CanResetTo(GitRevision? revision)
    {
        return revision is not null && !revision.IsArtificial;
    }

    /// <summary>
    ///     Indicates whether a tracked, non-submodule file can be reset to the first parent of a revision.
    /// </summary>
    /// <param name="revision">The selected revision.</param>
    /// <param name="item">The selected file.</param>
    /// <returns><see langword="true" /> if the file can be reset; otherwise, <see langword="false" />.</returns>
    public static bool CanResetFileToParent(GitRevision? revision, GitItemStatus? item)
    {
        return revision is { IsArtificial: false, HasParent: true, FirstParentId.IsZeroOrArtificial: false }
               && item is { IsTracked: true, IsNew: false, IsSubmodule: false };
    }

    /// <summary>
    ///     Indicates whether a tracked, non-submodule file present in a revision can be reset to that revision.
    /// </summary>
    /// <param name="revision">The selected revision.</param>
    /// <param name="item">The selected file.</param>
    /// <returns><see langword="true" /> if the file can be reset; otherwise, <see langword="false" />.</returns>
    public static bool CanResetFileToRevision(GitRevision? revision, GitItemStatus? item)
    {
        return revision is { IsArtificial: false }
               && item is { IsTracked: true, IsDeleted: false, IsSubmodule: false };
    }

    /// <summary>
    ///     Builds a soft reset to the parent of HEAD, preserving the undone commit's changes in the index.
    /// </summary>
    /// <returns>A command that moves HEAD back one commit and keeps the changes staged.</returns>
    public static ArgumentString BuildUndoLastCommit()
    {
        return Commands.Reset(ResetMode.Soft, "HEAD~1");
    }

    /// <summary>
    ///     Builds a reset command that moves the current branch to the selected revision.
    /// </summary>
    /// <param name="revision">The commit to reset to.</param>
    /// <param name="mode">The reset mode.</param>
    /// <returns>A command that changes repository state.</returns>
    public static ArgumentString BuildResetTo(GitRevision revision, ResetMode mode)
    {
        ArgumentNullException.ThrowIfNull(revision);
        if (revision.IsArtificial)
        {
            throw new ArgumentException("A real commit revision is required.", nameof(revision));
        }

        return Commands.Reset(mode, revision.Guid, quiet: false);
    }

    /// <summary>
    ///     Returns the confirmation text for discarding the given files, or <see langword="null" /> if there is nothing to
    ///     discard.
    /// </summary>
    public static string? BuildDiscardConfirmation(IReadOnlyList<GitItemStatus> items)
    {
        return items.Count == 0
            ? null
            : string.Format(
                items.Any(item => item.IsNew)
                    ? TranslatedStrings.ConfirmDiscardChangesAndDelete
                    : TranslatedStrings.ConfirmDiscardChanges,
                items.Count);
    }

    /// <summary>
    ///     Discards the selected unstaged changes; new files are deleted.
    /// </summary>
    public static bool Discard(IGitModule module, IReadOnlyList<GitItemStatus> items,
        IFullPathResolver fullPathResolver, out string output)
    {
        output = string.Empty;
        if (items.Count == 0)
        {
            return false;
        }

        bool resetAndDelete = items.Any(item => item.IsNew);
        bool succeeded =
            module.ResetChanges(default, items, resetAndDelete, fullPathResolver, out StringBuilder log, null);
        output = log.ToString();
        return succeeded && output.Length == 0;
    }

    /// <summary>
    ///     Resets one tracked file to the first parent of a revision without deleting new files.
    /// </summary>
    /// <param name="module">The repository module.</param>
    /// <param name="revision">The selected revision.</param>
    /// <param name="item">The selected file.</param>
    /// <param name="fullPathResolver">Resolves repository-relative paths.</param>
    /// <param name="output">Git output, including any reset errors.</param>
    /// <returns><see langword="true" /> if the reset completed without output; otherwise, <see langword="false" />.</returns>
    public static bool ResetFileToParent(IGitModule module, GitRevision revision, GitItemStatus item,
        IFullPathResolver fullPathResolver, out string output)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(revision);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(fullPathResolver);
        if (!CanResetFileToParent(revision, item))
        {
            throw new ArgumentException("A revision with a parent and a tracked non-submodule file are required.");
        }

        bool succeeded = module.ResetChanges(revision.FirstParentId, [item], false, fullPathResolver,
            out StringBuilder log,
            null);
        output = log.ToString();
        return succeeded && output.Length == 0;
    }

    /// <summary>
    ///     Resets one tracked file to a revision without deleting files absent from that revision.
    /// </summary>
    /// <param name="module">The repository module.</param>
    /// <param name="revision">The selected revision.</param>
    /// <param name="item">The selected file.</param>
    /// <param name="fullPathResolver">Resolves repository-relative paths.</param>
    /// <param name="output">Git output, including any reset errors.</param>
    /// <returns><see langword="true" /> if the reset completed without output; otherwise, <see langword="false" />.</returns>
    public static bool ResetFileToRevision(IGitModule module, GitRevision revision, GitItemStatus item,
        IFullPathResolver fullPathResolver, out string output)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(revision);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(fullPathResolver);
        if (!CanResetFileToRevision(revision, item))
        {
            throw new ArgumentException("A real revision and a tracked non-submodule file present in it are required.");
        }

        GitItemStatus resetItem = item.InvertStatus();
        bool succeeded = module.ResetChanges(revision.ObjectId, [resetItem], false, fullPathResolver,
            out StringBuilder log,
            null);
        output = log.ToString();
        return succeeded && output.Length == 0;
    }

    /// <summary>
    ///     Resets tracked files to HEAD, leaving untracked files in place.
    /// </summary>
    public static bool ResetAll(IGitModule module)
    {
        return module.ResetAllChanges(false);
    }
}
