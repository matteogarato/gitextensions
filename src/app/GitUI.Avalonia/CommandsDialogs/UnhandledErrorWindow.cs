using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using GitUI.Compat;

namespace GitUI.CommandsDialogs;

internal sealed class UnhandledErrorWindow : GitExtensionsFormBase
{
    private readonly TextBox _details;
    private readonly TextBlock _status = new() { Name = "lblErrorReportStatus", TextWrapping = TextWrapping.Wrap };

    public UnhandledErrorWindow(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Title = TranslatedStrings.UnhandledErrorTitle;
        Width = 700;
        Height = 500;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _details = new TextBox
        {
            Name = "txtErrorDetails",
            IsReadOnly = true,
            AcceptsReturn = true,
            Text = exception.ToString(),
            TextWrapping = TextWrapping.Wrap
        };
        Button copy = new() { Name = "btnCopyError", Content = TranslatedStrings.CommandLogCopy };
        copy.Click += (_, _) => ThreadHelper.FileAndForget(CopyAsync);
        Button close = new() { Name = "btnCloseError", Content = TranslatedStrings.Close, IsCancel = true };
        close.Click += (_, _) => Close();
        StackPanel buttons = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Children = { copy, close }
        };
        Grid.SetRow(_details, 1);
        Grid.SetRow(_status, 2);
        Grid.SetRow(buttons, 3);
        Content = new Grid
        {
            Margin = new Thickness(12),
            RowSpacing = 8,
            RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"),
            Children =
            {
                new TextBlock
                {
                    Text = TranslatedStrings.UnhandledErrorWarning, TextWrapping = TextWrapping.Wrap
                },
                _details,
                _status,
                buttons
            }
        };
    }

    private async Task CopyAsync()
    {
        try
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            IClipboard clipboard = Clipboard ??
                                   throw new InvalidOperationException(TranslatedStrings.AboutClipboardUnavailable);
            await clipboard.SetTextAsync(_details.Text ?? string.Empty);
            _status.Text = TranslatedStrings.UnhandledErrorCopied;
        }
        catch (Exception exception)
        {
            _status.Text = string.Format(TranslatedStrings.UnhandledErrorCopyFailed, exception.Message);
        }
    }
}
