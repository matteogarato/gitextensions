using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using GitCommands.Git;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitUI.Compat;
using GitUI.HelperDialogs;
using MessageBoxDefaultButton = GitExtensions.Shims.WinForms.MessageBoxDefaultButton;

namespace GitUI.CommandsDialogs;

internal sealed class SparseCheckoutWindow : GitExtensionsFormBase
{
    private readonly CancellationTokenSource _cancellation = new();
    private readonly IGitUiCommands _commands;
    private readonly IGitModule _module;
    private readonly TextBox _directories = new() { Name = "txtSparseDirectories", AcceptsReturn = true, MinHeight = 110 };
    private readonly TextBlock _state = new() { Name = "lblSparseState", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _status = new() { Name = "lblSparseStatus", TextWrapping = TextWrapping.Wrap };
    private readonly Button _enable = new() { Name = "btnEnableSparse", Content = TranslatedStrings.SparseEnable };
    private readonly Button _disable = new() { Name = "btnDisableSparse", Content = TranslatedStrings.SparseDisable };
    private readonly Button _refresh = new() { Name = "btnRefreshSparse", Content = TranslatedStrings.SparseRefresh };
    private bool? _enabled;
    private bool _busy;

    public SparseCheckoutWindow(IGitUiCommands commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands;
        _module = commands.Module;
        Title = TranslatedStrings.SparseTitle;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _enable.Click += (_, _) => ThreadHelper.FileAndForget(() => ApplyAsync(enable: true));
        _disable.Click += (_, _) => ThreadHelper.FileAndForget(() => ApplyAsync(enable: false));
        _refresh.Click += (_, _) => ThreadHelper.FileAndForget(RefreshAsync);
        Button close = new() { Content = TranslatedStrings.Close, IsCancel = true };
        close.Click += (_, _) => Close();
        Content = new StackPanel
        {
            Margin = new Thickness(12),
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = TranslatedStrings.SparseDescription, TextWrapping = TextWrapping.Wrap },
                _state,
                new TextBlock { Text = TranslatedStrings.SparseDirectories, TextWrapping = TextWrapping.Wrap },
                _directories,
                _status,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { _refresh, _enable, _disable, close }
                }
            }
        };
        UpdateControls();
        Opened += (_, _) => ThreadHelper.FileAndForget(RefreshAsync);
        Closed += (_, _) =>
        {
            _cancellation.Cancel();
            _cancellation.Dispose();
        };
    }

    private void UpdateControls()
    {
        _state.Text = _enabled switch
        {
            true => TranslatedStrings.SparseEnabled,
            false => TranslatedStrings.SparseDisabled,
            null => _busy ? TranslatedStrings.LoadingData : TranslatedStrings.SparseUnknown
        };
        _directories.IsEnabled = !_busy && _enabled is false;
        _enable.IsEnabled = !_busy && _enabled is false;
        _disable.IsEnabled = !_busy && _enabled is true;
        _refresh.IsEnabled = !_busy;
    }

    private async Task RefreshAsync()
    {
        if (_busy)
        {
            return;
        }

        if (!ReferenceEquals(_commands.Module, _module))
        {
            _enabled = null;
            _status.Text = TranslatedStrings.SparseStateChanged;
            UpdateControls();
            return;
        }

        _busy = true;
        _enabled = null;
        _status.Text = string.Empty;
        UpdateControls();
        CancellationToken token = _cancellation.Token;
        try
        {
            bool enabled = await SparseCheckoutWorkflow.IsEnabledAsync(_module, token);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
            _enabled = enabled;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (token.IsCancellationRequested)
            {
                return;
            }

            _status.Text = string.Format(TranslatedStrings.SparseReadError, exception.Message);
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                _busy = false;
                UpdateControls();
            }
        }
    }

    private async Task ApplyAsync(bool enable)
    {
        if (_busy || _enabled != !enable)
        {
            return;
        }

        string[] directories = (_directories.Text ?? string.Empty).Split('\n')
            .Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0).ToArray();
        if (enable && (directories.Length == 0 || directories.Any(string.IsNullOrWhiteSpace)
                       || directories.Any(directory => directory.Contains('\0'))))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.SparseInvalidDirectories);
            return;
        }

        string confirmation = enable ? TranslatedStrings.SparseEnableConfirm : TranslatedStrings.SparseDisableConfirm;
        if (MessageBoxes.Show(this, confirmation, TranslatedStrings.SparseTitle, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        _busy = true;
        _status.Text = string.Empty;
        UpdateControls();
        CancellationToken token = _cancellation.Token;
        bool commandStarted = false;
        try
        {
            bool current = await SparseCheckoutWorkflow.IsEnabledAsync(_module, token);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
            if (!ReferenceEquals(_commands.Module, _module) || current != _enabled)
            {
                _enabled = ReferenceEquals(_commands.Module, _module) ? current : null;
                _status.Text = TranslatedStrings.SparseStateChanged;
                return;
            }

            IGitCommand command = enable ? Commands.SetSparseCheckout(directories) : Commands.DisableSparseCheckout();
            commandStarted = true;
            if (_commands.StartCommandLineProcessDialog(this, command))
            {
                Close(true);
                return;
            }

            _commands.RepoChangedNotifier.Notify();
            _enabled = null;
            _status.Text = TranslatedStrings.SparseRefreshAfterFailure;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (!token.IsCancellationRequested)
            {
                _enabled = null;
                if (commandStarted)
                {
                    _commands.RepoChangedNotifier.Notify();
                }

                _status.Text = string.Format(commandStarted ? TranslatedStrings.SparseOperationError : TranslatedStrings.SparseReadError,
                    exception.Message);
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                _busy = false;
                UpdateControls();
            }
        }
    }
}
