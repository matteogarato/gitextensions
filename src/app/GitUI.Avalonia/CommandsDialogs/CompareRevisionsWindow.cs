using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using GitCommands;
using GitExtensions.Extensibility.Git;
using GitUI.Editor;

namespace GitUI.CommandsDialogs;

/// <summary>
///     Lists the files that differ between two revisions or a revision and the working tree.
/// </summary>
public sealed class CompareRevisionsWindow : Window
{
    private readonly FileViewer _diff = new() { Name = "compareDiffViewer" };

    private readonly CancellationTokenSequence _diffSequence = new();
    private readonly ListBox _files = new() { Name = "lstCompareFiles" };
    private readonly CancellationTokenSequence _filesSequence = new();
    private readonly ObjectId _firstId;
    private readonly bool _isWorkingTree;
    private readonly IGitModule _module;
    private readonly ObjectId _secondId;
    private readonly ObjectId _secondParentId;
    private readonly TextBlock _status = new() { Name = "lblCompareStatus", TextWrapping = TextWrapping.Wrap };

    /// <summary>
    ///     Initializes a new instance of the <see cref="CompareRevisionsWindow" /> class.
    /// </summary>
    /// <param name="module">The repository containing both revisions.</param>
    /// <param name="first">The baseline revision.</param>
    /// <param name="second">The target revision.</param>
    public CompareRevisionsWindow(IGitModule module, GitRevision first, GitRevision second)
        : this(module, first, second, false)
    {
    }

    /// <summary>
    ///     Initializes a comparison of a committed revision with the current working tree.
    /// </summary>
    /// <param name="module">The repository containing the revision and working tree.</param>
    /// <param name="revision">The committed revision to compare against the working tree.</param>
    public CompareRevisionsWindow(IGitModule module, GitRevision revision)
        : this(module, ValidateCommittedRevision(revision), new GitRevision(ObjectId.WorkTreeId), true)
    {
    }

    private CompareRevisionsWindow(IGitModule module, GitRevision first, GitRevision second, bool isWorkingTree)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        _module = module;
        _firstId = first.ObjectId;
        _isWorkingTree = isWorkingTree;
        _secondId = second.ObjectId;
        _secondParentId = second.FirstParentId;
        Title = string.Format(TranslatedStrings.CompareRevisionsWindowTitle, _firstId.ToShortString(),
            _isWorkingTree ? TranslatedStrings.WorkingDirectory : _secondId.ToShortString());
        Width = 1000;
        Height = 700;
        MinWidth = 640;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _files.ItemTemplate = new FuncDataTemplate<GitItemStatus>((item, _) => new TextBlock
        {
            Text = item is null ? string.Empty : FormatFile(item),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(4, 2)
        });
        _files.SelectionChanged += (_, _) => ThreadHelper.FileAndForget(LoadSelectedDiffAsync);
        _diff.SetDiffOptionsEnabled(true);
        _diff.DiffOptionsChanged += (_, _) => ThreadHelper.FileAndForget(LoadSelectedDiffAsync);

        Button close = new()
        {
            Content = TranslatedStrings.Close, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right
        };
        close.Click += (_, _) => Close();

        Grid content = new()
        {
            Margin = new Thickness(12),
            RowDefinitions = new RowDefinitions("2*,Auto,3*,Auto"),
            Children = { _files, _status, _diff, close }
        };
        Grid.SetRow(_status, 1);
        Grid.SetRow(_diff, 2);
        Grid.SetRow(close, 3);
        Content = content;

        Opened += (_, _) => ThreadHelper.FileAndForget(LoadFilesAsync);
        Closed += (_, _) =>
        {
            _filesSequence.Dispose();
            _diffSequence.Dispose();
        };
    }

    /// <summary>
    ///     Formats a changed file as a status letter followed by its path.
    /// </summary>
    internal static string FormatFile(GitItemStatus item)
    {
        char status = item.IsNew ? 'A'
            : item.IsDeleted ? 'D'
            : item.IsRenamed ? 'R'
            : item.IsCopied ? 'C'
            : 'M';

        return item.OldName is null
            ? $"{status}  {item.Name}"
            : $"{status}  {item.OldName} -> {item.Name}";
    }

    private static GitRevision ValidateCommittedRevision(GitRevision revision)
    {
        ArgumentNullException.ThrowIfNull(revision);
        if (revision.ObjectId.IsZeroOrArtificial)
        {
            throw new ArgumentException("A committed revision is required.", nameof(revision));
        }

        return revision;
    }

    private async Task LoadFilesAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        CancellationToken cancellationToken = _filesSequence.Next();
        _status.Text = TranslatedStrings.LoadingData;
        try
        {
            IReadOnlyList<GitItemStatus> files = await Task.Run(
                () => _module.GetDiffFilesWithSubmodulesStatus(_firstId, _secondId, _secondParentId,
                    cancellationToken: cancellationToken),
                cancellationToken);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            GitItemStatus? failed = files.FirstOrDefault(file => file.ErrorMessage is not null);
            if (failed is not null)
            {
                _status.Text = failed.ErrorMessage;
                return;
            }

            _files.ItemsSource = files;
            _status.Text = files.Count == 0
                ? TranslatedStrings.NoResultsFound
                : string.Format(TranslatedStrings.CompareRevisionsFileCount, files.Count);
            if (files.Count > 0)
            {
                _files.SelectedIndex = 0;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!cancellationToken.IsCancellationRequested)
            {
                _status.Text = exception.ToStringWithData();
            }
        }
    }

    private async Task LoadSelectedDiffAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        CancellationToken cancellationToken = _diffSequence.Next();
        if (_files.SelectedItem is not GitItemStatus file)
        {
            _diff.ViewPatch(string.Empty);
            return;
        }

        _diff.ViewPatch(string.Empty);
        string extraDiffArguments = _diff.ExtraDiffArguments;
        try
        {
            (Patch? patch, string? error) = await Task.Run(
                () => _module.GetSingleDiffAsync(
                    _firstId,
                    _secondId,
                    file.Name,
                    file.OldName,
                    extraDiffArguments,
                    _module.FilesEncoding,
                    false,
                    !_isWorkingTree || file.IsTracked,
                    false,
                    GitCommandConfiguration.Default,
                    cancellationToken),
                cancellationToken);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            _diff.ViewPatch(error ?? patch?.Text ?? patch?.Header ?? string.Empty);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!cancellationToken.IsCancellationRequested)
            {
                _diff.ViewPatch(exception.ToStringWithData());
            }
        }
    }
}
