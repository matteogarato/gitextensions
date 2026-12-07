using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;

namespace GitUI.UserControls;

/// <summary>
///     Browses the files of a revision one directory at a time.
/// </summary>
public sealed class RevisionFileTreePanel : UserControl
{
    private readonly ListBox _entries = new() { Name = "lstTreeEntries" };

    private readonly TextBlock _path = new()
    {
        Name = "lblTreePath", Margin = new Thickness(4), TextTrimming = TextTrimming.CharacterEllipsis
    };

    private readonly TextBox _search = new()
    {
        Name = "txtRevisionTreeSearch", PlaceholderText = TranslatedStrings.SearchRevisionFiles
    };

    private readonly CancellationTokenSequence _sequence = new();
    private IReadOnlyList<RevisionTreeEntry> _allEntries = [];
    private bool _applyingSearch;
    private string _directory = string.Empty;
    private IGitModule? _module;
    private ObjectId _revision;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevisionFileTreePanel" /> class.
    /// </summary>
    public RevisionFileTreePanel()
    {
        Button up = new() { Name = "btnTreeUp", Content = "..", Margin = new Thickness(4, 0) };
        up.Click += (_, _) => NavigateUp();
        DockPanel header = new() { LastChildFill = true };
        DockPanel.SetDock(up, Dock.Left);
        header.Children.Add(up);
        header.Children.Add(_path);
        DockPanel root = new() { LastChildFill = true };
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        DockPanel.SetDock(_search, Dock.Top);
        root.Children.Add(_search);
        root.Children.Add(_entries);
        Content = root;

        _search.TextChanged += (_, _) => ApplySearch();
        _entries.SelectionChanged += (_, _) =>
        {
            if (!_applyingSearch)
            {
                SelectedFileChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        MenuItem history = new() { Name = "mnuTreeHistory", Header = TranslatedStrings.FileHistory };
        MenuItem blame = new() { Name = "mnuTreeBlame", Header = TranslatedStrings.BlameFile };
        MenuItem copyPath = new() { Name = "mnuTreeCopyPath", Header = TranslatedStrings.CopyPathMenu };
        MenuItem copyFullPath = new() { Name = "mnuTreeCopyFullPath", Header = TranslatedStrings.CopyFullPathMenu };
        history.Click += (_, _) =>
        {
            if (SelectedFile is not null)
            {
                FileActivated?.Invoke(this, EventArgs.Empty);
            }
        };
        blame.Click += (_, _) =>
        {
            if (SelectedFile is not null)
            {
                BlameRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        copyPath.Click += (_, _) =>
        {
            if (_entries.SelectedItem is RevisionTreeEntry entry)
            {
                CopyPathRequested?.Invoke(this, entry.Path);
            }
        };
        copyFullPath.Click += (_, _) =>
        {
            if (_entries.SelectedItem is RevisionTreeEntry entry)
            {
                CopyFullPathRequested?.Invoke(this, entry.Path);
            }
        };
        ContextMenu menu = new() { ItemsSource = new[] { history, blame, copyPath, copyFullPath } };
        _entries.SelectionChanged += (_, _) =>
        {
            history.IsEnabled = blame.IsEnabled = SelectedFile is not null;
            copyPath.IsEnabled = copyFullPath.IsEnabled = _entries.SelectedItem is RevisionTreeEntry;
        };
        history.IsEnabled = false;
        blame.IsEnabled = false;
        copyPath.IsEnabled = false;
        copyFullPath.IsEnabled = false;
        _entries.ContextMenu = menu;
        _entries.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(_entries).Properties.IsRightButtonPressed || e.Source is not Visual source)
            {
                return;
            }

            ListBoxItem? item = source.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
            if (item?.DataContext is RevisionTreeEntry entry)
            {
                _entries.SelectedItem = entry;
            }
            else
            {
                _entries.SelectedItem = null;
            }
        }, RoutingStrategies.Tunnel);
        _entries.DoubleTapped += (_, _) => OpenSelected();
        _entries.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Enter:
                    OpenSelected();
                    e.Handled = true;
                    break;
                case Key.Back:
                    NavigateUp();
                    e.Handled = true;
                    break;
            }
        };
    }

    /// <summary>
    ///     Gets the selected file entry, or <see langword="null" /> for directories, submodules or no selection.
    /// </summary>
    public RevisionTreeEntry? SelectedFile
    {
        get => _entries.SelectedItem is RevisionTreeEntry { ObjectType: GitObjectType.Blob } entry ? entry : null;
    }

    /// <summary>
    ///     Gets the revision currently browsed.
    /// </summary>
    public ObjectId Revision
    {
        get => _revision;
    }

    /// <summary>
    ///     Raised when the selected entry changes.
    /// </summary>
    public event EventHandler? SelectedFileChanged;

    /// <summary>
    ///     Raised when a file entry is activated (double click or Enter).
    /// </summary>
    public event EventHandler? FileActivated;

    /// <summary>
    ///     Raised when blame is requested for the selected file.
    /// </summary>
    public event EventHandler? BlameRequested;

    /// <summary>
    ///     Raised when the repository-relative path of the selected entry should be copied.
    /// </summary>
    public event EventHandler<string>? CopyPathRequested;

    /// <summary>
    ///     Raised when the full working-tree path of the selected entry should be copied.
    /// </summary>
    public event EventHandler<string>? CopyFullPathRequested;

    /// <summary>
    ///     Shows the root of <paramref name="revision" />.
    /// </summary>
    public void Show(IGitModule module, ObjectId revision)
    {
        _module = module;
        _revision = revision;
        Load(string.Empty);
    }

    /// <summary>
    ///     Shows the containing directory of <paramref name="path" /> and selects the file when it exists in the
    ///     revision.
    /// </summary>
    /// <param name="module">The repository.</param>
    /// <param name="revision">The revision whose tree is browsed.</param>
    /// <param name="path">The repository-relative file path.</param>
    public void ShowFile(IGitModule module, ObjectId revision, string path)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string normalizedPath = path.Replace('\\', '/');
        _search.Text = string.Empty;
        _module = module;
        _revision = revision;
        Load(RevisionTreeWorkflow.GetParentDirectory(normalizedPath) ?? string.Empty, normalizedPath);
    }

    /// <summary>
    ///     Clears the tree.
    /// </summary>
    public void Clear()
    {
        _module = null;
        _sequence.Next();
        _allEntries = [];
        _entries.ItemsSource = null;
        _path.Text = string.Empty;
    }

    private void Load(string directory, string? selectedPath = null)
    {
        if (_module is null || _revision.IsZero || _revision.IsArtificial)
        {
            Clear();
            return;
        }

        IGitModule module = _module;
        ObjectId revision = _revision;
        CancellationToken cancellationToken = _sequence.Next();
        _directory = directory;
        _path.Text = "/" + directory;
        _allEntries = [];
        _entries.ItemsSource = null;
        ThreadHelper.FileAndForget(async () =>
        {
            try
            {
                IReadOnlyList<RevisionTreeEntry> entries = await Task.Run(
                    () => RevisionTreeWorkflow.ListDirectory(module, revision, directory, cancellationToken),
                    cancellationToken);
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
                _allEntries = entries;
                ApplySearch();
                _entries.SelectedItem = _entries.Items.OfType<RevisionTreeEntry>()
                    .FirstOrDefault(entry => entry.Path == selectedPath);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        });
    }

    private void NavigateUp()
    {
        if (RevisionTreeWorkflow.GetParentDirectory(_directory) is { } parent)
        {
            _search.Text = string.Empty;
            Load(parent);
        }
    }

    private void OpenSelected()
    {
        if (_entries.SelectedItem is not RevisionTreeEntry entry)
        {
            return;
        }

        if (entry.IsDirectory)
        {
            _search.Text = string.Empty;
            Load(entry.Path);
        }
        else if (entry.ObjectType == GitObjectType.Blob)
        {
            FileActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ApplySearch()
    {
        string filter = _search.Text ?? string.Empty;
        RevisionTreeEntry? selected = _entries.SelectedItem as RevisionTreeEntry;
        RevisionTreeEntry[] entries = [.. _allEntries.Where(entry => TreeSearch.Matches(entry.DisplayName, filter))];
        _applyingSearch = true;
        try
        {
            _entries.ItemsSource = entries;
            if (selected is not null && entries.Contains(selected))
            {
                _entries.SelectedItem = selected;
            }
        }
        finally
        {
            _applyingSearch = false;
        }

        if (selected is not null && _entries.SelectedItem is null)
        {
            SelectedFileChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
