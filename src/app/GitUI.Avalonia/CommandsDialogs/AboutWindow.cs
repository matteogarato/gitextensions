using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitUI.Compat;

namespace GitUI.CommandsDialogs;

internal sealed class AboutWindow : GitExtensionsFormBase
{
    private readonly CancellationTokenSource _cancellation = new();
    private readonly Button _copy = new() { Name = "btnCopyEnvironment", IsEnabled = false };

    private readonly TextBox _information = new()
    {
        Name = "txtAboutInformation",
        IsReadOnly = true,
        AcceptsReturn = true,
        MinHeight = 130,
        TextWrapping = TextWrapping.Wrap
    };

    private readonly IGitModule _module;

    private readonly TextBlock _status = new() { Name = "lblAboutStatus", TextWrapping = TextWrapping.Wrap };

    public AboutWindow(IGitModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        _module = module;
        Title = TranslatedStrings.AboutTitle;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _copy.Content = TranslatedStrings.AboutCopyEnvironment;
        _copy.Click += (_, _) => ThreadHelper.FileAndForget(CopyAsync);
        Button close = new() { Name = "btnCloseAbout", Content = TranslatedStrings.Close, IsCancel = true };
        close.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(12),
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = AppSettings.ApplicationName, FontSize = 20 },
                _information,
                _status,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { _copy, close }
                }
            }
        };

        UpdateInformation(TranslatedStrings.LoadingData);
        Opened += (_, _) => ThreadHelper.FileAndForget(LoadGitVersionAsync);
        Closed += (_, _) =>
        {
            _cancellation.Cancel();
            _cancellation.Dispose();
        };
    }

    private void UpdateInformation(string gitVersion)
    {
        _information.Text = string.Join(Environment.NewLine,
            $"{AppSettings.ApplicationName} {AppSettings.ProductVersion}",
            string.Format(TranslatedStrings.AboutGitVersion, gitVersion),
            string.Format(TranslatedStrings.AboutOperatingSystem,
                $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})"),
            RuntimeInformation.FrameworkDescription);
    }

    private async Task LoadGitVersionAsync()
    {
        CancellationToken cancellationToken = _cancellation.Token;
        string version;
        try
        {
            ExecutionResult result = await _module.GitExecutable.ExecuteAsync(new GitArgumentBuilder("--version"),
                cancellationToken: cancellationToken);
            result.ThrowIfErrorExit();
            version = result.StandardOutput.Trim();
            if (string.IsNullOrEmpty(version))
            {
                throw new InvalidDataException("Git returned an empty version.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            version = string.Format(TranslatedStrings.AboutGitVersionFailed, exception.Message);
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                UpdateInformation(version);
                _copy.IsEnabled = true;
            }
        });
    }

    private async Task CopyAsync()
    {
        try
        {
            IClipboard clipboard = Clipboard ??
                                   throw new InvalidOperationException(TranslatedStrings.AboutClipboardUnavailable);
            await clipboard.SetTextAsync(_information.Text ?? string.Empty);
            _status.Text = TranslatedStrings.AboutCopied;
        }
        catch (Exception exception)
        {
            _status.Text = string.Format(TranslatedStrings.AboutCopyFailed, exception.Message);
        }
    }
}
