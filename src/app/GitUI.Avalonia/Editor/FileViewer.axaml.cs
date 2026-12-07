using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.Search;
using GitUI.Compat;

namespace GitUI.Editor;

// TODO(avalonia-port): milestone M1.3 — a read-only patch viewer on AvaloniaEdit.
// The WinForms FileViewer's view modes (blob, blame, ranges), encodings, syntax highlighting,
// and margins arrive in later milestones.
public partial class FileViewer : GitExtensionsControl
{
    private static readonly Regex _hunkHeader = new(
        @"^@@ -[0-9]+(?:,[0-9]+)? \+[0-9]+(?:,[0-9]+)? @@", RegexOptions.NonBacktracking);

    private int? _contextLines;
    private int[] _hunks = [];

    private Bitmap? _image;

    public FileViewer()
    {
        InitializeComponent();

        TextEditor.TextArea.TextView.LineTransformers.Add(new DiffLineColorizer());
        TextEditor.TextArea.SelectionChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
        TextEditor.TextArea.Caret.PositionChanged += (_, _) => UpdateHunkButtons();
        btnFind.Click += (_, _) => OpenSearch();
        btnPreviousHunk.Click += (_, _) => NavigateHunk(false);
        btnNextHunk.Click += (_, _) => NavigateHunk(true);
        btnCopyPatch.Click += (_, _) => ThreadHelper.FileAndForget(CopyPatchAsync);

        InitializeComplete();
        btnFind.Content = TranslatedStrings.FindInFile;
        btnPreviousHunk.Content = TranslatedStrings.PreviousHunk;
        btnNextHunk.Content = TranslatedStrings.NextHunk;
        btnCopyPatch.Content = TranslatedStrings.DiffCopyPatch;
        lblDiffWhitespace.Text = TranslatedStrings.DiffWhitespaceLabel;
        lblDiffContext.Text = TranslatedStrings.DiffContextLabel;
        txtDiffContext.PlaceholderText = TranslatedStrings.DiffContextDefault;
        btnApplyDiffContext.Content = TranslatedStrings.DiffContextApply;
        btnApplyDiffContext.Click += (_, _) => ApplyDiffContext();
        txtDiffContext.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                ApplyDiffContext();
                e.Handled = true;
            }
        };
        cbxDiffWhitespace.ItemsSource = new[]
        {
            TranslatedStrings.DiffWhitespaceNone, TranslatedStrings.DiffWhitespaceEndOfLine,
            TranslatedStrings.DiffWhitespaceChanges, TranslatedStrings.DiffWhitespaceAll
        };
        cbxDiffWhitespace.SelectedIndex = 0;
        cbxDiffWhitespace.SelectionChanged += (_, _) => DiffOptionsChanged?.Invoke(this, EventArgs.Empty);
        UpdateHunkButtons();
    }

    /// <summary>
    ///     Gets the displayed text.
    /// </summary>
    public string Text
    {
        get => TextEditor.Document?.Text ?? string.Empty;
    }

    /// <summary>
    ///     Gets the offset of the current selection.
    /// </summary>
    public int SelectionPosition
    {
        get => TextEditor.TextArea.Selection.SurroundingSegment.Offset;
    }

    /// <summary>
    ///     Gets the length of the current selection.
    /// </summary>
    public int SelectionLength
    {
        get => TextEditor.TextArea.Selection.Length;
    }

    internal string ExtraDiffArguments
    {
        get
        {
            string whitespace = cbxDiffWhitespace.SelectedIndex switch
            {
                0 => string.Empty,
                1 => "--ignore-space-at-eol",
                2 => "--ignore-space-change",
                3 => "--ignore-all-space",
                _ => throw new InvalidOperationException("Unknown whitespace option.")
            };
            string context = _contextLines is int count
                ? "--unified=" + count.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            return string.Join(" ", new[] { whitespace, context }.Where(argument => argument.Length > 0));
        }
    }

    /// <summary>
    ///     Occurs when the selected text changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    internal event EventHandler? DiffOptionsChanged;

    internal void SetDiffOptionsEnabled(bool enabled)
    {
        diffOptions.IsVisible = enabled;
    }

    private void ApplyDiffContext()
    {
        string text = (txtDiffContext.Text ?? string.Empty).Trim();
        int? context = null;
        if (text.Length > 0)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int count))
            {
                lblDiffContextError.Text = TranslatedStrings.DiffContextInvalid;
                lblDiffContextError.IsVisible = true;
                return;
            }

            context = count;
        }

        lblDiffContextError.IsVisible = false;
        if (_contextLines != context)
        {
            _contextLines = context;
            DiffOptionsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Shows a unified diff (patch) text.
    /// </summary>
    public void ViewPatch(string? text)
    {
        imagePreview.Source = null;
        _image?.Dispose();
        _image = null;
        imageScrollViewer.IsVisible = false;
        TextEditor.IsVisible = true;
        textActions.IsVisible = true;
        TextEditor.Document ??= new TextDocument();
        TextEditor.Document.Text = text ?? string.Empty;
        btnCopyPatch.IsVisible = TextEditor.Document.Text.StartsWith("diff --git ", StringComparison.Ordinal)
                                 || TextEditor.Document.Text.StartsWith("diff --cc ", StringComparison.Ordinal)
                                 || TextEditor.Document.Text.StartsWith("diff --combined ", StringComparison.Ordinal);
        lblCopyPatchError.IsVisible = false;
        _hunks =
        [
            .. TextEditor.Document.Lines
                .Where(line => line.Length >= 4 && TextEditor.Document.GetCharAt(line.Offset) == '@'
                                                && _hunkHeader.IsMatch(
                                                    TextEditor.Document.GetText(line.Offset, line.Length)))
                .Select(line => line.Offset)
        ];
        TextEditor.Select(0, 0);
        TextEditor.ScrollToHome();
        UpdateHunkButtons();
    }

    internal void ViewImage(Bitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);
        imagePreview.Source = null;
        _image?.Dispose();
        _image = image;
        TextEditor.Document.Text = string.Empty;
        TextEditor.IsVisible = false;
        _hunks = [];
        textActions.IsVisible = false;
        imagePreview.Source = image;
        imageScrollViewer.IsVisible = true;
    }

    private async Task CopyPatchAsync()
    {
        IClipboard? clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
        {
            lblCopyPatchError.Text = TranslatedStrings.AboutClipboardUnavailable;
            lblCopyPatchError.IsVisible = true;
            return;
        }

        lblCopyPatchError.IsVisible = false;
        string selectedText = TextEditor.TextArea.Selection.GetText();
        await clipboard.SetTextAsync(selectedText.Length > 0 ? selectedText : Text);
    }

    private void NavigateHunk(bool forward)
    {
        int caret = TextEditor.CaretOffset;
        int? target = forward
            ? _hunks.Cast<int?>().FirstOrDefault(offset => offset > caret)
            : _hunks.Cast<int?>().LastOrDefault(offset => offset < caret);
        if (target is not int offset)
        {
            return;
        }

        TextEditor.CaretOffset = offset;
        TextEditor.Select(offset, 0);
        TextEditor.ScrollTo(TextEditor.Document.GetLineByOffset(offset).LineNumber, 1);
        TextEditor.Focus();
        UpdateHunkButtons();
    }

    private void UpdateHunkButtons()
    {
        int caret = TextEditor.CaretOffset;
        btnPreviousHunk.IsEnabled = _hunks.Any(offset => offset < caret);
        btnNextHunk.IsEnabled = _hunks.Any(offset => offset > caret);
    }

    private void OpenSearch()
    {
        SearchPanel panel = TextEditor.SearchPanel
                            ?? throw new InvalidOperationException("The file viewer search panel was not initialized.");
        panel.IsReplaceMode = false;
        panel.Open();
        if (!TextEditor.TextArea.Selection.IsEmpty && !TextEditor.TextArea.Selection.IsMultiline)
        {
            panel.SearchPattern = TextEditor.TextArea.Selection.GetText();
        }

        Dispatcher.UIThread.Post(panel.Reactivate, DispatcherPriority.Input);
    }

    /// <summary>
    ///     Colors added/removed/section lines of a unified diff, approximating the WinForms
    ///     diff highlight service until the full highlighting port lands.
    /// </summary>
    private sealed class DiffLineColorizer : DocumentColorizingTransformer
    {
        private static readonly IBrush _addedBrush = new SolidColorBrush(Colors.SeaGreen).ToImmutable();
        private static readonly IBrush _removedBrush = new SolidColorBrush(Colors.IndianRed).ToImmutable();
        private static readonly IBrush _sectionBrush = new SolidColorBrush(Colors.SteelBlue).ToImmutable();

        protected override void ColorizeLine(DocumentLine line)
        {
            string text = CurrentContext.Document.GetText(line.Offset, Math.Min(line.Length, 4));
            IBrush? brush = text switch
            {
                _ when text.StartsWith("+++") || text.StartsWith("---") => _sectionBrush,
                _ when text.StartsWith("@@") => _sectionBrush,
                _ when text.StartsWith('+') => _addedBrush,
                _ when text.StartsWith('-') => _removedBrush,
                _ => null
            };

            if (brush is not null)
            {
                ChangeLinePart(line.Offset, line.EndOffset,
                    element => element.TextRunProperties.SetForegroundBrush(brush));
            }
        }
    }
}
