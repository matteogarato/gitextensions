using Avalonia.Controls;
using GitExtensions.Extensibility.Git;
using GitUI.Compat;
using GitUI.UserControls;

namespace GitUI.LeftPanel;

// TODO(avalonia-port): milestone M1.4b — the WinForms RepoObjectsTree's nested branch
// folders, submodules, favorites, filtering, and context menus arrive in later milestones.
public partial class RepoObjectsTree : GitExtensionsControl
{
    private Dictionary<TreeViewItem, bool>? _expandedBeforeSearch;

    public RepoObjectsTree()
    {
        InitializeComponent();

        treeMain.SelectionChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
        txtTreeSearch.PlaceholderText = TranslatedStrings.SearchRepositoryObjects;
        txtTreeSearch.TextChanged += (_, _) => ApplySearch();

        InitializeComplete();
    }

    /// <summary>
    ///     Gets the ref of the selected node, or <see langword="null" /> for group nodes.
    /// </summary>
    public IGitRef? SelectedRef
    {
        get => (treeMain.SelectedItem as TreeViewItem)?.Tag as IGitRef;
    }

    /// <summary>
    ///     Gets the selected stash, or <see langword="null" />.
    /// </summary>
    public GitStash? SelectedStash
    {
        get => (treeMain.SelectedItem as TreeViewItem)?.Tag as GitStash;
    }

    /// <summary>
    ///     Gets the selected worktree, or <see langword="null" />.
    /// </summary>
    public GitWorktree? SelectedWorktree
    {
        get => (treeMain.SelectedItem as TreeViewItem)?.Tag as GitWorktree;
    }

    /// <summary>
    ///     Occurs when the selected node changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     Occurs when the user requests to copy a worktree path.
    /// </summary>
    public event EventHandler<string>? CopyWorktreePathRequested;

    /// <summary>
    ///     Occurs when the user requests to switch to a worktree.
    /// </summary>
    public event EventHandler<string>? OpenWorktreeRequested;

    /// <summary>
    ///     Occurs when the user requests to remove a worktree.
    /// </summary>
    public event EventHandler<string>? DeleteWorktreeRequested;

    /// <summary>
    ///     Occurs when the user requests to open a worktree in the file manager.
    /// </summary>
    public event EventHandler<string>? ShowWorktreeInFolderRequested;

    /// <summary>
    ///     Fills the tree from the repository refs, stashes, and worktrees.
    /// </summary>
    /// <param name="refs">The repository refs to display.</param>
    /// <param name="stashes">The stashes to display.</param>
    /// <param name="worktrees">The worktrees to display.</param>
    /// <param name="currentWorkingDir">The path of the currently open worktree.</param>
    public void SetRefs(IReadOnlyList<IGitRef> refs, IReadOnlyList<GitStash>? stashes = null,
        IReadOnlyList<GitWorktree>? worktrees = null, string? currentWorkingDir = null)
    {
        stashes ??= [];
        worktrees ??= [];
        StringComparison pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        string? normalizedCurrentWorkingDir = currentWorkingDir is null
            ? null
            : Path.TrimEndingDirectorySeparator(currentWorkingDir);

        TreeViewItem stashesNode = new()
        {
            Header = $"{TranslatedStrings.Stashes} ({stashes.Count})",
            ItemsSource = stashes.Select(stash => new TreeViewItem { Header = stash.Summary, Tag = stash })
                .ToArray()
        };
        TreeViewItem worktreesNode = new()
        {
            Header = $"{TranslatedStrings.Worktrees} ({worktrees.Count})",
            ItemsSource = worktrees.Select(worktree =>
                    CreateWorktreeNode(worktree, normalizedCurrentWorkingDir, pathComparison))
                .ToArray(),
            IsExpanded = worktrees.Count > 0
        };
        TreeViewItem branchesNode = CreateGroupNode(TranslatedStrings.Branches,
            refs.Where(gitRef => gitRef is { IsHead: true, IsTag: false }));
        TreeViewItem remotesNode = CreateGroupNode(TranslatedStrings.Remotes, refs.Where(gitRef => gitRef.IsRemote));
        TreeViewItem tagsNode = CreateGroupNode(TranslatedStrings.Tags, refs.Where(gitRef => gitRef.IsTag));
        branchesNode.IsExpanded = true;

        treeMain.ItemsSource = new[] { branchesNode, remotesNode, tagsNode, worktreesNode, stashesNode };
        _expandedBeforeSearch = null;
        ApplySearch();

        return;

        static TreeViewItem CreateGroupNode(string caption, IEnumerable<IGitRef> groupRefs)
        {
            TreeViewItem[] children =
            [
                .. groupRefs
                    .OrderBy(gitRef => gitRef.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(gitRef => new TreeViewItem
                    {
                        Header = gitRef.IsSelected ? $"* {gitRef.Name}" : gitRef.Name, Tag = gitRef
                    })
            ];
            return new TreeViewItem { Header = $"{caption} ({children.Length})", ItemsSource = children };
        }

        TreeViewItem CreateWorktreeNode(GitWorktree worktree, string? normalizedCurrentWorkingDir,
            StringComparison pathComparison)
        {
            string normalizedWorktreePath = Path.TrimEndingDirectorySeparator(worktree.Path);
            bool isCurrent = normalizedCurrentWorkingDir is not null
                             && string.Equals(normalizedWorktreePath, normalizedCurrentWorkingDir, pathComparison);
            string name = Path.GetFileName(normalizedWorktreePath);
            name = string.IsNullOrEmpty(name) ? worktree.Path : name;

            TreeViewItem node = new()
            {
                Header = $"{(isCurrent ? "* " : "")}{worktree.GetDisplayName(name)}", Tag = worktree
            };
            MenuItem openWorktree = new() { Header = TranslatedStrings.SwitchWorktreeCaption };
            MenuItem deleteWorktree = new() { Header = TranslatedStrings.DeleteWorktreeMenu };
            MenuItem copyPath = new() { Header = TranslatedStrings.CopyFullPathMenu };
            MenuItem showInFolder = new() { Header = TranslatedStrings.ShowInFolderMenu };
            openWorktree.Click += (_, _) => OpenWorktreeRequested?.Invoke(this, worktree.Path);
            deleteWorktree.Click += (_, _) => DeleteWorktreeRequested?.Invoke(this, worktree.Path);
            node.DoubleTapped += (_, _) =>
            {
                if (openWorktree.IsEnabled && Directory.Exists(worktree.Path))
                {
                    OpenWorktreeRequested?.Invoke(this, worktree.Path);
                }
            };
            copyPath.Click += (_, _) => CopyWorktreePathRequested?.Invoke(this, worktree.Path);
            showInFolder.Click += (_, _) => ShowWorktreeInFolderRequested?.Invoke(this, worktree.Path);
            openWorktree.IsEnabled = !isCurrent && !worktree.IsDeleted && Directory.Exists(worktree.Path);
            deleteWorktree.IsEnabled = openWorktree.IsEnabled && !worktree.IsMain;
            showInFolder.IsEnabled = Directory.Exists(worktree.Path);
            ContextMenu contextMenu = new()
            {
                ItemsSource = new[] { openWorktree, deleteWorktree, copyPath, showInFolder }
            };
            contextMenu.Opening += (_, _) =>
            {
                bool exists = Directory.Exists(worktree.Path);
                openWorktree.IsEnabled = !isCurrent && !worktree.IsDeleted && exists;
                deleteWorktree.IsEnabled = openWorktree.IsEnabled && !worktree.IsMain;
                showInFolder.IsEnabled = exists;
            };
            node.ContextMenu = contextMenu;
            ToolTip.SetTip(node, worktree.Path);
            return node;
        }
    }

    private void ApplySearch()
    {
        if (treeMain.ItemsSource is not IEnumerable<TreeViewItem> groups)
        {
            return;
        }

        string filter = txtTreeSearch.Text ?? string.Empty;
        bool searching = filter.Length > 0;
        if (searching && _expandedBeforeSearch is null)
        {
            _expandedBeforeSearch = groups.ToDictionary(group => group, group => group.IsExpanded);
        }

        foreach (TreeViewItem group in groups)
        {
            bool anyVisible = false;
            if (group.ItemsSource is IEnumerable<TreeViewItem> children)
            {
                foreach (TreeViewItem child in children)
                {
                    string name = child.Tag is GitWorktree worktree
                        ? worktree.Path
                        : child.Header?.ToString() ?? string.Empty;
                    bool visible = !searching || TreeSearch.Matches(name, filter)
                                              || TreeSearch.Matches(child.Header?.ToString() ?? string.Empty, filter);
                    if (!visible && child.IsSelected)
                    {
                        child.IsSelected = false;
                    }

                    child.IsVisible = visible;
                    anyVisible |= visible;
                }
            }

            group.IsVisible = !searching || anyVisible;
            if (group is { IsVisible: false, IsSelected: true })
            {
                group.IsSelected = false;
            }

            if (searching)
            {
                group.IsExpanded = true;
            }
            else if (_expandedBeforeSearch is not null && _expandedBeforeSearch.TryGetValue(group, out bool expanded))
            {
                group.IsExpanded = expanded;
            }
        }

        if (!searching)
        {
            _expandedBeforeSearch = null;
        }
    }
}
