using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using GitExtensions.Extensibility.Git;
using GitUI.Compat;
using Color = Avalonia.Media.Color;

namespace GitUI.UserControls;

/// <summary>
///     Actions offered by the changed-file list context menu.
/// </summary>
public enum FileListAction
{
    CopyPath,
    CopyFullPath,
    Open,
    OpenWithDifftool,
    ShowInFolder,
    ShowInFileTree,
    ResetFileToSelectedRevision,
    ResetFileToFirstParent
}

// TODO(avalonia-port): grouping, filtering, staging interactions, and the full context menus
// of the WinForms FileStatusList (2,198 LOC) arrive in later milestones.
public partial class FileStatusList : GitExtensionsControl
{
    public FileStatusList()
    {
        InitializeComponent();

        btnFileHistory.Content = TranslatedStrings.FileHistory;
        btnBlameFile.Content = TranslatedStrings.BlameFile;
        btnFileHistory.Click += (_, _) => FileHistoryRequested?.Invoke(this, EventArgs.Empty);
        btnBlameFile.Click += (_, _) => BlameRequested?.Invoke(this, EventArgs.Empty);
        MenuItem copyPath = new() { Header = TranslatedStrings.CopyPathMenu };
        MenuItem copyFullPath = new() { Header = TranslatedStrings.CopyFullPathMenu };
        MenuItem openFile = new() { Header = TranslatedStrings.OpenFileMenu };
        MenuItem openWithDifftool = new() { Header = TranslatedStrings.OpenWithDifftoolMenu };
        MenuItem showInFolder = new() { Header = TranslatedStrings.ShowInFolderMenu };
        MenuItem showInFileTree = new() { Header = TranslatedStrings.ShowInFileTree };
        MenuItem resetFileToSelectedRevision = new() { Header = TranslatedStrings.ResetFileToSelectedRevisionMenu };
        MenuItem resetFileToFirstParent = new() { Header = TranslatedStrings.ResetFileToFirstParentMenu };
        copyPath.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.CopyPath);
        copyFullPath.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.CopyFullPath);
        openFile.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.Open);
        openWithDifftool.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.OpenWithDifftool);
        showInFolder.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.ShowInFolder);
        showInFileTree.Click += (_, _) => PathActionRequested?.Invoke(this, FileListAction.ShowInFileTree);
        resetFileToSelectedRevision.Click +=
            (_, _) => PathActionRequested?.Invoke(this, FileListAction.ResetFileToSelectedRevision);
        resetFileToFirstParent.Click +=
            (_, _) => PathActionRequested?.Invoke(this, FileListAction.ResetFileToFirstParent);
        MenuItem[] menuItems =
        [
            copyPath, copyFullPath, openFile, openWithDifftool, showInFolder, showInFileTree,
            resetFileToSelectedRevision, resetFileToFirstParent
        ];
        ContextMenu menu = new() { ItemsSource = menuItems };
        menu.Opening += (_, _) =>
        {
            bool hasSelectedFile = SelectedItem is not null;
            foreach (MenuItem item in menuItems)
            {
                item.IsEnabled = hasSelectedFile;
            }

            openWithDifftool.IsEnabled = hasSelectedFile && CanOpenWithDifftool;
            resetFileToSelectedRevision.IsEnabled = hasSelectedFile && CanResetFileToSelectedRevision;
            resetFileToFirstParent.IsEnabled = hasSelectedFile && CanResetFileToFirstParent;
        };
        lstFiles.ContextMenu = menu;
        lstFiles.ItemTemplate = new FuncDataTemplate<GitItemStatus?>(CreateFileRow);
        lstFiles.SelectionChanged += (_, _) =>
        {
            UpdateActionState();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        };

        InitializeComplete();
        UpdateActionState();
    }

    /// <summary>
    ///     Gets the selected file status item, or <see langword="null" />.
    /// </summary>
    public GitItemStatus? SelectedItem
    {
        get => lstFiles.SelectedItem as GitItemStatus;
    }

    /// <summary>
    ///     Gets or sets whether the selected revision can be compared with its parent by a diff tool.
    /// </summary>
    public bool CanOpenWithDifftool { get; set; }

    /// <summary>
    ///     Gets or sets whether the selected file can be reset to the selected revision.
    /// </summary>
    public bool CanResetFileToSelectedRevision { get; set; }

    /// <summary>
    ///     Gets or sets whether the selected file can be reset to the first parent of the selected revision.
    /// </summary>
    public bool CanResetFileToFirstParent { get; set; }

    /// <summary>
    ///     Occurs when the selected file changes (named like the WinForms event).
    /// </summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>
    ///     Occurs when the file history action is requested for the selected file.
    /// </summary>
    public event EventHandler? FileHistoryRequested;

    /// <summary>
    ///     Occurs when the blame action is requested for the selected file.
    /// </summary>
    public event EventHandler? BlameRequested;

    /// <summary>
    ///     Occurs when a context menu action is requested for the selected file.
    /// </summary>
    public event EventHandler<FileListAction>? PathActionRequested;

    /// <summary>
    ///     Shows the given diff items.
    /// </summary>
    public void SetDiffs(IReadOnlyList<GitItemStatus> items)
    {
        lstFiles.ItemsSource = items;
        lblCount.Text = $"{items.Count} {(items.Count == 1 ? "file" : "files")}";

        // Like the WinForms FileStatusList, select the first file automatically.
        if (items.Count > 0)
        {
            lstFiles.SelectedIndex = 0;
        }

        UpdateActionState();
    }

    public void Clear()
    {
        lstFiles.ItemsSource = null;
        lblCount.Text = string.Empty;
        UpdateActionState();
    }

    private void UpdateActionState()
    {
        bool hasSelectedFile = SelectedItem is not null;
        btnFileHistory.IsEnabled = hasSelectedFile;
        btnBlameFile.IsEnabled = hasSelectedFile;
    }

    private static Control CreateFileRow(GitItemStatus? item, INameScope nameScope)
    {
        // Avalonia rebuilds the template with null content while clearing recycled containers.
        if (item is null)
        {
            return new Panel();
        }

        (string marker, Color color) = item switch
        {
            { IsNew: true } => ("A", Colors.SeaGreen),
            { IsDeleted: true } => ("D", Colors.IndianRed),
            { IsRenamed: true } => ("R", Colors.SteelBlue),
            _ => ("M", Colors.Goldenrod)
        };

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                new TextBlock
                {
                    Text = marker,
                    Foreground = new SolidColorBrush(color),
                    FontWeight = FontWeight.Bold,
                    Width = 18,
                    Margin = new Thickness(4, 0, 0, 0)
                },
                new TextBlock { Text = item.Name, TextTrimming = TextTrimming.CharacterEllipsis }
            }
        };
    }
}
