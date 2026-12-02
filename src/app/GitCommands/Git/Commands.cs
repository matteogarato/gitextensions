using GitCommands.Git.Extensions;
using GitCommands.Git.Tag;
using GitCommands.Settings;
using GitExtensions.Extensibility.Git;
using GitExtUtils;

namespace GitCommands.Git;

public static partial class Commands
{
    /// <summary>
    ///     Enables a cone-mode sparse checkout for the specified directories.
    /// </summary>
    /// <param name="directories">Repository-relative directories to include.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand SetSparseCheckout(IReadOnlyList<string> directories)
    {
        ArgumentNullException.ThrowIfNull(directories);
        if (directories.Count == 0 || directories.Any(directory => string.IsNullOrWhiteSpace(directory)
                                                                 || directory.IndexOfAny(['\0', '\r', '\n']) >= 0))
        {
            throw new ArgumentException("At least one directory is required.", nameof(directories));
        }

        GitArgumentBuilder arguments = new("sparse-checkout") { "set", "--cone", "--" };
        foreach (string directory in directories)
        {
            arguments.Add(directory.Quote());
        }

        return new GitCommand(false, true, arguments);
    }

    /// <summary>
    ///     Disables sparse checkout and restores the full working tree.
    /// </summary>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand DisableSparseCheckout()
    {
        return new GitCommand(false, true, new GitArgumentBuilder("sparse-checkout") { "disable" });
    }

    /// <summary>
    ///     Moves a local branch to a revision, subject to Git's worktree checks.
    /// </summary>
    /// <param name="branchName">The local branch name.</param>
    /// <param name="revision">The destination commit.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand ResetOtherBranch(string branchName, ObjectId revision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branchName);
        if (revision.IsZeroOrArtificial)
        {
            throw new ArgumentException("A real revision is required.", nameof(revision));
        }

        return new GitCommand(false, true,
            new GitArgumentBuilder("branch") { "--force", "--", branchName.Quote(), revision.ToString() });
    }

    /// <summary>
    ///     Adds files matching the supplied pathspecs, optionally previewing the operation.
    /// </summary>
    /// <param name="pathspecs">Git pathspecs relative to the repository.</param>
    /// <param name="force">Whether ignored files may be added.</param>
    /// <param name="dryRun">Whether to only show the files that would be added.</param>
    /// <returns>A local Git command.</returns>
    public static IGitCommand AddFiles(IReadOnlyList<string> pathspecs, bool force, bool dryRun)
    {
        ArgumentNullException.ThrowIfNull(pathspecs);
        if (pathspecs.Count == 0 || pathspecs.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("At least one non-empty pathspec is required.", nameof(pathspecs));
        }

        GitArgumentBuilder arguments = new("add") { { dryRun, "--dry-run" }, { force, "--force" }, "--" };
        foreach (string pathspec in pathspecs)
        {
            arguments.Add(pathspec.Quote());
        }

        return new GitCommand(false, !dryRun, arguments);
    }

    /// <summary>
    ///     Removes a clean, unlocked linked worktree without forcing removal.
    /// </summary>
    /// <param name="path">The path of the worktree to remove.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand RemoveWorktree(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new GitCommand(false, true, new GitArgumentBuilder("worktree") { "remove", "--", path.Quote() });
    }

    /// <summary>
    ///     Starts a bisect session.
    /// </summary>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand BeginBisect()
    {
        return new GitCommand(false, true, new GitArgumentBuilder("bisect") { "start" });
    }

    /// <summary>
    ///     Starts a bisect session with an explicitly classified range.
    /// </summary>
    /// <param name="bad">A revision known to be bad.</param>
    /// <param name="good">A revision known to be good.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand BeginBisect(ObjectId bad, ObjectId good)
    {
        if (bad.IsZeroOrArtificial || good.IsZeroOrArtificial || bad == good)
        {
            throw new ArgumentException("Two distinct real revisions are required.");
        }

        return new GitCommand(false, true, new GitArgumentBuilder("bisect") { "start", bad.ToString(), good.ToString() });
    }

    /// <summary>
    ///     Marks a revision, or the current revision, during a bisect session.
    /// </summary>
    /// <param name="option">The bisect classification.</param>
    /// <param name="revision">The revision to mark, or <see langword="null" /> for HEAD.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand MarkBisect(GitBisectOption option, ObjectId? revision = null)
    {
        if (revision is { IsZeroOrArtificial: true })
        {
            throw new ArgumentException("A real revision is required.", nameof(revision));
        }

        return new GitCommand(false, true, new GitArgumentBuilder("bisect")
        {
            option,
            { revision.HasValue, revision?.ToString() }
        });
    }

    /// <summary>
    ///     Ends a bisect session and restores the original checkout.
    /// </summary>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand EndBisect()
    {
        return new GitCommand(false, true, new GitArgumentBuilder("bisect") { "reset" });
    }

    public static IGitCommand CheckoutBranch(
        string branchName,
        bool remote,
        LocalChangesAction localChanges = LocalChangesAction.DontChange,
        CheckoutNewBranchMode newBranchMode = CheckoutNewBranchMode.DontCreate,
        string? newBranchName = null)
    {
        return new GitCommand(false, true,
            new GitArgumentBuilder("checkout")
            {
                { localChanges is LocalChangesAction.Merge, "--merge" },
                { localChanges is LocalChangesAction.Reset, "--force" },
                { remote && newBranchMode is CheckoutNewBranchMode.Create, $"-b {newBranchName.Quote()}" },
                { remote && newBranchMode is CheckoutNewBranchMode.Reset, $"-B {newBranchName.Quote()}" },
                { remote && newBranchMode is CheckoutNewBranchMode.Create, "--track" },
                branchName.QuoteNe()
            });
    }

    public static IGitCommand CreateTag(GitCreateTagArgs gitCreateTagArgs, string? tagMessageFileName,
        Func<string?, string?> getPathForGitExecution)
    {
        Validate(gitCreateTagArgs, tagMessageFileName);

        return new GitCommand(false, true,
            new GitArgumentBuilder("tag")
            {
                { gitCreateTagArgs.Force, "-f" },
                GetArgumentForOperation(gitCreateTagArgs),
                {
                    gitCreateTagArgs.Operation.CanProvideMessage(),
                    $"-F {getPathForGitExecution(tagMessageFileName).Quote()}"
                },
                gitCreateTagArgs.TagName.Trim().Quote(),
                "--",
                gitCreateTagArgs.ObjectId
            });

        static string? GetArgumentForOperation(GitCreateTagArgs gitCreateTagArgs)
        {
            return gitCreateTagArgs.Operation switch
            {
                /* Lightweight */
                TagOperation.Lightweight => null,
                /* Annotate */
                TagOperation.Annotate => "-a",
                /* Sign with default GPG */
                TagOperation.SignWithDefaultKey => "-s",
                /* Sign with specific GPG */
                TagOperation.SignWithSpecificKey => $"-u {gitCreateTagArgs.SignKeyId}",
                _ => throw new NotSupportedException($"Invalid tag operation: {gitCreateTagArgs.Operation}")
            };
        }

        static void Validate(GitCreateTagArgs gitCreateTagArgs, string? tagMessageFileName)
        {
            if (gitCreateTagArgs.ObjectId.IsArtificial)
            {
                throw new ArgumentException("A valid, non-artificial revision is required for tagging.",
                    nameof(gitCreateTagArgs.ObjectId));
            }

            if (string.IsNullOrWhiteSpace(gitCreateTagArgs.TagName))
            {
                throw new ArgumentException("TagName is required.");
            }

            if (gitCreateTagArgs.Operation.CanProvideMessage() && string.IsNullOrWhiteSpace(tagMessageFileName))
            {
                throw new ArgumentException("TagMessageFileName is required.");
            }

            if (gitCreateTagArgs.Operation == TagOperation.SignWithSpecificKey &&
                string.IsNullOrWhiteSpace(gitCreateTagArgs.SignKeyId))
            {
                throw new ArgumentException("SignKeyId is required.");
            }
        }
    }

    /// <summary>
    ///     Builds a command to delete a local tag.
    /// </summary>
    /// <param name="tagName">The tag name to delete.</param>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand DeleteTag(string tagName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tagName);

        return new GitCommand(false, true,
            new GitArgumentBuilder("tag") { "-d", "--", tagName.QuoteNe() });
    }

    /// <summary>
    ///     Builds a command to run Git garbage collection for the current repository.
    /// </summary>
    /// <returns>A state-changing local Git command.</returns>
    public static IGitCommand GarbageCollect()
    {
        return new GitCommand(false, true,
            new GitArgumentBuilder("gc"));
    }

    public static IGitCommand DeleteBranch(IReadOnlyCollection<IGitRef> branches, bool force)
    {
        ArgumentNullException.ThrowIfNull(branches);
        if (branches.Count == 0)
        {
            throw new ArgumentException("At least one branch is required.", nameof(branches));
        }

        var hasRemoteBranch = branches.Any(branch => branch.IsRemote);
        var hasNonRemoteBranch = branches.Any(branch => !branch.IsRemote);
        return new GitCommand(false, true,
            new GitArgumentBuilder("branch")
            {
                "--delete",
                { force, "--force" },
                { hasRemoteBranch && hasNonRemoteBranch, "--all" },
                { hasRemoteBranch && !hasNonRemoteBranch, "--remotes" },
                branches.Select(branch => branch.Name.Quote())
            });
    }

    public static IGitCommand DeleteRemoteBranches(string remote, IEnumerable<string> branchLocalNames)
    {
        ArgumentNullException.ThrowIfNull(remote);
        ArgumentNullException.ThrowIfNull(branchLocalNames);

        return new GitCommand(true, true,
            new GitArgumentBuilder("push")
            {
                remote, branchLocalNames.Select(branch => $":refs/heads/{branch.Quote()}")
            });
    }
}
