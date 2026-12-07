using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GitExtensions.Extensibility.Git;
using GitUI.UserControls;

namespace GitUI.AvaloniaTests;

public sealed class FileStatusListTests
{
    [AvaloniaFact]
    public void Clear_should_not_throw_after_SetDiffs()
    {
        FileStatusList list = new();
        Window window = new() { Content = list };
        window.Show();

        list.SetDiffs([new GitItemStatus("a.txt"), new GitItemStatus("b.txt")]);
        Dispatcher.UIThread.RunJobs();

        Action act = () =>
        {
            list.Clear();
            Dispatcher.UIThread.RunJobs();
        };

        act.Should().NotThrow();
    }

    [AvaloniaFact]
    public void PathActionRequested_should_raise_open_with_difftool_for_selected_file()
    {
        FileStatusList list = new();
        Window window = new() { Content = list };
        window.Show();
        list.SetDiffs([new GitItemStatus("file.txt")]);
        list.CanOpenWithDifftool = true;
        FileListAction? requestedAction = null;
        list.PathActionRequested += (_, action) => requestedAction = action;

        ListBox listBox = list.FindControl<ListBox>("lstFiles")
                          ?? throw new InvalidOperationException("The changed-file list was not created.");
        ContextMenu menu = listBox.ContextMenu
                           ?? throw new InvalidOperationException("The changed-file context menu was not created.");
        MenuItem menuItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.OpenWithDifftoolMenu));
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        requestedAction.Should().Be(FileListAction.OpenWithDifftool);
        window.Close();
    }

    [AvaloniaFact]
    public void PathActionRequested_should_raise_reset_file_to_first_parent_for_selected_file()
    {
        FileStatusList list = new();
        Window window = new() { Content = list };
        window.Show();
        list.SetDiffs([new GitItemStatus("file.txt")]);
        list.CanResetFileToFirstParent = true;
        FileListAction? requestedAction = null;
        list.PathActionRequested += (_, action) => requestedAction = action;

        ListBox listBox = list.FindControl<ListBox>("lstFiles")
                          ?? throw new InvalidOperationException("The changed-file list was not created.");
        ContextMenu menu = listBox.ContextMenu
                           ?? throw new InvalidOperationException("The changed-file context menu was not created.");
        MenuItem menuItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.ResetFileToFirstParentMenu));
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        requestedAction.Should().Be(FileListAction.ResetFileToFirstParent);
        window.Close();
    }

    [AvaloniaFact]
    public void PathActionRequested_should_raise_reset_file_to_selected_revision_for_selected_file()
    {
        FileStatusList list = new();
        Window window = new() { Content = list };
        window.Show();
        list.SetDiffs([new GitItemStatus("file.txt")]);
        list.CanResetFileToSelectedRevision = true;
        FileListAction? requestedAction = null;
        list.PathActionRequested += (_, action) => requestedAction = action;

        ListBox listBox = list.FindControl<ListBox>("lstFiles")
                          ?? throw new InvalidOperationException("The changed-file list was not created.");
        ContextMenu menu = listBox.ContextMenu
                           ?? throw new InvalidOperationException("The changed-file context menu was not created.");
        MenuItem menuItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.ResetFileToSelectedRevisionMenu));
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        requestedAction.Should().Be(FileListAction.ResetFileToSelectedRevision);
        window.Close();
    }
}
