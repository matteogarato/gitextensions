using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using GitCommands;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtUtils.GitUI.Theming;
using GitUI.Compat;
using GitUI.Theming;
using GitUI.UserControls.RevisionGrid.Graph;
using GitUI.UserControls.RevisionGrid.Graph.Rendering;
using Color = System.Drawing.Color;

namespace GitUI.UserControls.RevisionGrid;

// Twin of the enum declared in GitUI/UserControls/RevisionGrid/RevisionGridControl.cs.
public enum RevisionGraphDrawStyle
{
    Normal,
    DrawNonRelativesGray,
    HighlightSelected
}

// TODO(avalonia-port): milestones M1.1/M1.2 — a revision list with the commit graph column,
// streamed by the shared RevisionReader and shaped by the shared RevisionGraph model.
// Ref labels, avatars, and the ColumnProvider pattern of the WinForms RevisionGridControl
// come in later milestones.
public partial class RevisionGridControl : GitExtensionsControl
{
    private const int _rowHeight = 24;
    private const int _graphColumnWidth = 160;
    private readonly FilterInfo _filterInfo = new();

    private readonly CancellationTokenSequence _refreshSequence = new();
    private readonly RevisionGraph _revisionGraph = new();
    private readonly List<GitRevision> _revisions = [];
    private RevisionGraphConfig _config = new();
    private bool _headHighlighted;
    private ObjectId? _headId;
    private IGitModule? _module;
    private ILookup<ObjectId, IGitRef>? _refsByObjectId;

    public RevisionGridControl()
    {
        InitializeComponent();

        txtRevisionFilter.PlaceholderText = TranslatedStrings.RevisionFilterWatermark;
        ComboBoxItem messageOption = new()
        {
            Content = TranslatedStrings.RevisionFilterMessage, Tag = RevisionSearchField.Message
        };
        cbxRevisionFilterField.Items.Add(messageOption);
        cbxRevisionFilterField.Items.Add(new ComboBoxItem
        {
            Content = TranslatedStrings.RevisionFilterAuthor, Tag = RevisionSearchField.Author
        });
        cbxRevisionFilterField.Items.Add(new ComboBoxItem
        {
            Content = TranslatedStrings.RevisionFilterCommitter, Tag = RevisionSearchField.Committer
        });
        cbxRevisionFilterField.Items.Add(new ComboBoxItem
        {
            Content = TranslatedStrings.DiffContent, Tag = RevisionSearchField.DiffContent
        });
        cbxRevisionFilterField.SelectedItem = messageOption;
        btnApplyRevisionFilter.Content = TranslatedStrings.ApplyFilter;
        btnClearRevisionFilter.Content = TranslatedStrings.ClearFilter;
        btnMoreRevisionFilters.Content = TranslatedStrings.MoreFilters;
        btnMoreRevisionFilters.Click += (_, _) => ThreadHelper.FileAndForget(ShowMoreFiltersAsync);
        btnApplyRevisionFilter.Click += (_, _) => ApplyRevisionFilter();
        btnClearRevisionFilter.Click += (_, _) => ClearRevisionFilter();
        txtRevisionFilter.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                ApplyRevisionFilter();
            }
        };

        lstRevisions.ItemTemplate =
            new FuncDataTemplate<GitRevision>((_, _) => new RevisionRowControl(this), true);
        lstRevisions.SelectionChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);

        InitializeComplete();
    }

    /// <summary>
    ///     Gets the revision currently selected in the list, or <see langword="null" />.
    /// </summary>
    public GitRevision? SelectedRevision
    {
        get => lstRevisions.SelectedItem as GitRevision;
    }

    /// <summary>
    ///     Gets the selected revisions in their displayed order.
    /// </summary>
    public IReadOnlyList<GitRevision> SelectedRevisions
    {
        get
        {
            var selected = (lstRevisions.SelectedItems?.OfType<GitRevision>() ?? [])
                .ToHashSet<GitRevision>();
            return _revisions.Where(selected.Contains).ToArray<GitRevision>();
        }
    }

    /// <summary>
    ///     Occurs when the selected revision changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     Selects and scrolls to the given revision if it is loaded.
    /// </summary>
    public void SelectRevision(ObjectId objectId)
    {
        var revision = _revisions.Find(r => r.ObjectId == objectId);
        if (revision is not null)
        {
            lstRevisions.SelectedItems?.Clear();
            lstRevisions.SelectedItem = revision;
            lstRevisions.ScrollIntoView(revision);
        }
    }

    public bool GoToRef(string refName)
    {
        var revision = _revisions.FirstOrDefault(candidate =>
            candidate.Refs.Any(gitRef => string.Equals(gitRef.Name, refName, StringComparison.Ordinal)));
        if (revision is null)
        {
            return false;
        }

        SelectRevision(revision.ObjectId);
        return true;
    }

    /// <summary>
    ///     Starts (re)loading the history of <paramref name="module" /> in the background,
    ///     streaming batches into the list as they are parsed.
    /// </summary>
    public void ReloadRevisions(IGitModule module)
    {
        _module = module;
        var cancellationToken = _refreshSequence.Next();

        _revisions.Clear();
        _revisionGraph.Clear();
        _config = new RevisionGraphConfig();
        _headId = module.GetCurrentCheckout();
        _headHighlighted = false;
        lstRevisions.ItemsSource = null;
        lblLoadingStatus.Text = "Loading…";
        Lazy<ObjectId> currentCheckout = new(module.GetCurrentCheckout);
        string revisionFilter = _filterInfo.GetRevisionFilter(currentCheckout);

        RevisionObserver observer = new(this, cancellationToken);
        ThreadHelper.FileAndForget(() =>
        {
            // Like the WinForms grid: fetch the refs first so they can be attached to the
            // revisions as they stream in (ref labels; square graph nodes).
            _refsByObjectId = module.GetRefs(RefsFilter.NoFilter)
                .Where(gitRef => !gitRef.ObjectId.IsZero)
                .ToLookup(gitRef => gitRef.ObjectId);

            RevisionReader reader = new(module);
            reader.GetLog(observer, revisionFilter, RevisionFilterOptions.BuildPathSpec(_filterInfo.PathFilter), false,
                "autostash", cancellationToken);
        });
    }

    private void ApplyRevisionFilter()
    {
        var module = _module;
        if (module is null)
        {
            return;
        }

        if (cbxRevisionFilterField.SelectedItem is not ComboBoxItem { Tag: RevisionSearchField field })
        {
            throw new InvalidOperationException("A revision filter field must be selected.");
        }

        var text = txtRevisionFilter.Text ?? string.Empty;
        _filterInfo.Apply(new RevisionFilter(
            text,
            field == RevisionSearchField.Message,
            field == RevisionSearchField.Committer,
            field == RevisionSearchField.Author,
            field == RevisionSearchField.DiffContent));
        ReloadRevisions(module);
    }

    private async Task ShowMoreFiltersAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (_module is not { } module || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        IReadOnlyList<string> branches;
        try
        {
            btnMoreRevisionFilters.IsEnabled = false;
            branches = await Task.Run(() => module.GetRefs(RefsFilter.NoFilter)
                .Where(gitRef => gitRef.IsHead || gitRef.IsRemote)
                .Select(gitRef => gitRef.CompleteName)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            MessageBoxes.ShowError(owner as GitExtensions.Shims.WinForms.IWin32Window, exception.ToStringWithData());
            btnMoreRevisionFilters.IsEnabled = true;
            return;
        }

        if (_module != module || !owner.IsVisible)
        {
            btnMoreRevisionFilters.IsEnabled = true;
            return;
        }

        RevisionFilterOptions current = new()
        {
            DateFrom = _filterInfo.ByDateFrom ? _filterInfo.DateFrom : null,
            DateTo = _filterInfo.ByDateTo ? _filterInfo.DateTo : null,
            PathFilter = _filterInfo.PathFilter,
            BranchFilter = _filterInfo.BranchFilter,
            HideMergeCommits = _filterInfo.HideMergeCommits,
            IgnoreCase = _filterInfo.IgnoreCase,
            CommitsLimit = _filterInfo.ByCommitsLimit ? _filterInfo.CommitsLimit : null,
            ShowOnlyFirstParent = _filterInfo.ShowOnlyFirstParent,
            ShowCurrentBranchOnly = _filterInfo.ShowCurrentBranchOnly,
            ShowReflogReferences = _filterInfo.ShowReflogReferences,
            SimplifyByDecoration = _filterInfo.ShowSimplifyByDecoration
        };
        RevisionFilterOptions? result;
        try
        {
            result = await new RevisionFilterWindow(current, branches).ShowDialog<RevisionFilterOptions?>(owner);
        }
        finally
        {
            btnMoreRevisionFilters.IsEnabled = true;
        }

        if (result is null || _module != module || !owner.IsVisible)
        {
            return;
        }

        _filterInfo.ByDateFrom = result.DateFrom is not null;
        if (result.DateFrom is { } from)
        {
            _filterInfo.DateFrom = from;
        }

        _filterInfo.ByDateTo = result.DateTo is not null;
        if (result.DateTo is { } to)
        {
            // The whole end day is included.
            _filterInfo.DateTo = to.AddDays(1).AddSeconds(-1);
        }

        _filterInfo.ByPathFilter = result.PathFilter.Length > 0;
        _filterInfo.PathFilter = result.PathFilter;
        _filterInfo.ByBranchFilter = result.BranchFilter.Length > 0;
        _filterInfo.BranchFilter = result.BranchFilter;
        _filterInfo.HideMergeCommits = result.HideMergeCommits;
        _filterInfo.IgnoreCase = result.IgnoreCase;
        _filterInfo.ByCommitsLimit = result.CommitsLimit.HasValue;
        if (result.CommitsLimit is { } commitsLimit)
        {
            _filterInfo.CommitsLimit = commitsLimit;
        }

        _filterInfo.ShowOnlyFirstParent = result.ShowOnlyFirstParent;
        _filterInfo.ShowCurrentBranchOnly = result.ShowCurrentBranchOnly;
        _filterInfo.ShowReflogReferences = result.ShowReflogReferences;
        _filterInfo.ShowSimplifyByDecoration = result.SimplifyByDecoration;
        ReloadRevisions(module);
    }

    private void ClearRevisionFilter()
    {
        txtRevisionFilter.Text = string.Empty;
        cbxRevisionFilterField.SelectedItem = cbxRevisionFilterField.Items
            .OfType<ComboBoxItem>()
            .Single(item => item.Tag is RevisionSearchField.Message);
        ApplyRevisionFilter();
    }

    /// <summary>
    ///     Adds a batch to the shared graph model on the reader thread (like the WinForms grid
    ///     does), so rows are already shaped when the UI displays them.
    /// </summary>
    private void AddToGraph(IReadOnlyList<GitRevision> batch, CancellationToken cancellationToken)
    {
        foreach (var revision in batch)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            if (_refsByObjectId is not null)
            {
                revision.Refs = [.. _refsByObjectId[revision.ObjectId]];
            }

            _revisionGraph.Add(revision);
        }

        // Mark the current checkout and its ancestry as relative once its node has arrived;
        // without this every lane renders in the non-relative gray.
        if (!_headHighlighted && _headId is { } headId && _revisionGraph.TryGetNode(headId, out _))
        {
            _revisionGraph.HighlightBranch(headId);
            _headHighlighted = true;
        }

        var lastRowIndex = _revisionGraph.Count - 1;
        _revisionGraph.CacheTo(lastRowIndex, lastRowIndex, cancellationToken);
    }

    private void AppendRevisions(IReadOnlyList<GitRevision> batch,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _revisions.AddRange(batch);

        // Swapping the ItemsSource per batch keeps the virtualized list simple; batches are
        // few (the reader flushes at most every 500 ms).
        lstRevisions.ItemsSource = _revisions.ToArray();
        lblLoadingStatus.Text = $"{_revisions.Count} revisions…";
    }

    private void OnLoadingCompleted(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        // The graph rows straightened after the final CacheTo become visible only when the
        // realized row controls render again, so refresh the list once at the end.
        lstRevisions.ItemsSource = _revisions.ToArray();
        lblLoadingStatus.Text = $"{_revisions.Count} revisions";

        // Like the WinForms grid, select a row when loading finishes.
        if (lstRevisions.SelectedItem is null && _revisions.Count > 0)
        {
            lstRevisions.SelectedIndex = 0;
        }
    }

    private void OnLoadingError(Exception exception, CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            lblLoadingStatus.Text = $"Failed to load revisions: {exception.Message}";
        }
    }

    private enum RevisionSearchField
    {
        Message,
        Author,
        Committer,
        DiffContent
    }

    private sealed class RevisionObserver(RevisionGridControl owner, CancellationToken cancellationToken)
        : IObserver<IReadOnlyList<GitRevision>>
    {
        void IObserver<IReadOnlyList<GitRevision>>.OnCompleted()
        {
            owner._revisionGraph.LoadingCompleted();

            // Finish the row cache (including segment straightening); before this final pass
            // GetSegmentsForRow reports the cache dirty and rows render without a graph.
            var lastRowIndex = owner._revisionGraph.Count - 1;
            owner._revisionGraph.CacheTo(lastRowIndex, lastRowIndex, cancellationToken);

            Dispatcher.UIThread.Post(() => owner.OnLoadingCompleted(cancellationToken));
        }

        void IObserver<IReadOnlyList<GitRevision>>.OnError(Exception error)
        {
            Dispatcher.UIThread.Post(() => owner.OnLoadingError(error, cancellationToken));
        }

        public void OnNext(IReadOnlyList<GitRevision> value)
        {
            owner.AddToGraph(value, cancellationToken);
            Dispatcher.UIThread.Post(() => owner.AppendRevisions(value, cancellationToken));
        }
    }

    /// <summary>
    ///     One list row: graph cell, subject, author, date. Recycled by the virtualizing panel;
    ///     content follows the <c>DataContext</c>.
    /// </summary>
    private sealed class RevisionRowControl : Grid
    {
        private readonly TextBlock _author;
        private readonly TextBlock _date;
        private readonly GraphCellControl _graph;
        private readonly StackPanel _messagePanel;
        private readonly TextBlock _subject;

        public RevisionRowControl(RevisionGridControl owner)
        {
            Height = _rowHeight;
            ColumnDefinitions = new ColumnDefinitions($"{_graphColumnWidth},*,180,140");

            _graph = new GraphCellControl(owner) { ClipToBounds = true };
            _subject = CreateTextBlock(0);
            _messagePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 2, 0), ClipToBounds = true
            };
            _messagePanel.Children.Add(_subject);
            _author = CreateTextBlock(8, 0.85);
            _date = CreateTextBlock(8, 0.7);

            SetColumn(_graph, 0);
            SetColumn(_messagePanel, 1);
            SetColumn(_author, 2);
            SetColumn(_date, 3);
            Children.Add(_graph);
            Children.Add(_messagePanel);
            Children.Add(_author);
            Children.Add(_date);

            return;

            static TextBlock CreateTextBlock(int leftMargin, double opacity = 1)
            {
                return new TextBlock
                {
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(leftMargin, 0, 2, 0),
                    Opacity = opacity
                };
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (DataContext is GitRevision revision)
            {
                // The subject TextBlock is the persistent last child; only ref chips are rebuilt.
                _messagePanel.Children.RemoveRange(0, _messagePanel.Children.Count - 1);
                foreach (var gitRef in revision.Refs)
                {
                    _messagePanel.Children.Insert(_messagePanel.Children.Count - 1, RefLabels.CreateChip(gitRef));
                }

                _subject.Text = revision.Subject;
                _author.Text = revision.Author ?? string.Empty;
                _date.Text = revision.AuthorDate.ToString("yyyy-MM-dd HH:mm");
                _graph.Revision = revision;
            }
        }
    }

    /// <summary>
    ///     Ref label chips (branch/tag/remote), colored like the WinForms
    ///     <c>RevisionGridRefRenderer</c> from the <see cref="AppColor" /> palette.
    /// </summary>
    private static class RefLabels
    {
        private static readonly IBrush _branchBrush = CreateBrush(AppColor.Branch);
        private static readonly IBrush _remoteBranchBrush = CreateBrush(AppColor.RemoteBranch);
        private static readonly IBrush _tagBrush = CreateBrush(AppColor.Tag);
        private static readonly IBrush _otherBrush = CreateBrush(AppColor.OtherTag);

        public static Border CreateChip(IGitRef gitRef)
        {
            var brush = gitRef switch
            {
                { IsTag: true } => _tagBrush,
                { IsRemote: true } => _remoteBranchBrush,
                { IsHead: true } => _branchBrush,
                _ => _otherBrush
            };

            return new Border
            {
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 0),
                Margin = new Thickness(0, 3, 6, 3),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = gitRef.Name,
                    Foreground = brush,
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        private static IBrush CreateBrush(AppColor appColor)
        {
            var color = appColor.GetThemeColor();
            return new SolidColorBrush(Avalonia.Media.Color.FromArgb(color.A, color.R, color.G, color.B)).ToImmutable();
        }
    }

    /// <summary>
    ///     Renders the graph cell of one row with the ported <see cref="GraphRenderer" />.
    /// </summary>
    private sealed class GraphCellControl(RevisionGridControl owner) : Control
    {
        private GitRevision? _revision;

        public GitRevision? Revision
        {
            get => _revision;
            set
            {
                _revision = value;
                InvalidateVisual();
            }
        }

        public override void Render(DrawingContext context)
        {
            if (_revision is null
                || owner._headId is not { } headId
                || !owner._revisionGraph.TryGetRowIndex(_revision.ObjectId, out var rowIndex))
            {
                return;
            }

            // Like the WinForms grid, only paint rows the row cache has fully prepared
            // (drawing looks at the neighbor rows, hence the margin of 2). During loading
            // the reader thread grows the cache concurrently; rows near the frontier are
            // skipped now and repainted with the next batch refresh.
            if (rowIndex + 2 >= owner._revisionGraph.GetCachedCount())
            {
                return;
            }

            try
            {
                GraphRenderer.DrawItem(owner._config, context, rowIndex, _rowHeight,
                    owner._revisionGraph.GetSegmentsForRow,
                    RevisionGraphDrawStyle.DrawNonRelativesGray,
                    headId);
            }
            catch (Exception)
            {
                // The row cache can shift under a concurrent CacheTo while loading;
                // skip this frame, the next refresh repaints the row.
            }
        }
    }
}
