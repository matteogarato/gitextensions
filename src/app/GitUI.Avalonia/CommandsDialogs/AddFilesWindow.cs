using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GitCommands.Git;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitUI.Compat;
using GitUI.HelperDialogs;

namespace GitUI.CommandsDialogs;

/// <summary>
///     Previews and stages files selected by Git pathspecs.
/// </summary>
public sealed class AddFilesWindow : GitExtensionsFormBase
{
    private readonly IGitUiCommands _commands;
    private readonly TextBox _pathspecs = new() { Name = "pathspecs", AcceptsReturn = true, MinHeight = 75 };
    private readonly CheckBox _force = new() { Name = "force", Content = TranslatedStrings.ForceFull };

    /// <summary>
    ///     Initializes a new instance of the <see cref="AddFilesWindow" /> class.
    /// </summary>
    /// <param name="commands">Commands used to run Git with process feedback.</param>
    /// <param name="pathspec">Initial pathspec, or <see langword="null" /> for the whole working tree.</param>
    public AddFilesWindow(IGitUiCommands commands, string? pathspec = null)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands;
        _pathspecs.Text = pathspec ?? ".";
        Title = TranslatedStrings.AddFilesTitle;
        Width = 480;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button preview = new() { Name = "preview", Content = TranslatedStrings.AddFilesPreview };
        preview.Click += (_, _) => RunAdd(dryRun: true);
        Button add = new() { Name = "add", Content = TranslatedStrings.AddFilesTitle, IsDefault = true };
        add.Click += (_, _) => RunAdd(dryRun: false);
        Button cancel = new() { Content = TranslatedStrings.Cancel, IsCancel = true };
        cancel.Click += (_, _) => Close(false);
        Content = new StackPanel
        {
            Margin = new Thickness(12),
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = TranslatedStrings.AddFilesPathspecs },
                _pathspecs,
                _force,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { preview, add, cancel }
                }
            }
        };
    }

    private void RunAdd(bool dryRun)
    {
        string[] paths = (_pathspecs.Text ?? string.Empty)
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        if (paths.Length == 0 || paths.Any(string.IsNullOrWhiteSpace))
        {
            MessageBoxes.ShowError(this, TranslatedStrings.AddFilesPathspecRequired);
            return;
        }

        IGitCommand command = Commands.AddFiles(paths, _force.IsChecked == true, dryRun);
        if (dryRun)
        {
            FormProcess.ShowDialog(this, _commands, command.Arguments, _commands.Module.WorkingDir, null, false);
            return;
        }

        if (_commands.StartCommandLineProcessDialog(this, command))
        {
            Close(true);
        }
    }
}
