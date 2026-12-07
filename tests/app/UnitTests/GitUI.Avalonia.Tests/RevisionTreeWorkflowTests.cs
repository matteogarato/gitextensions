using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using GitUI.UserControls;
using Microsoft.VisualStudio.Threading;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class RevisionTreeWorkflowTests
{
    [Fact]
    public void Sort_should_list_directories_first_and_strip_the_directory_prefix()
    {
        IObjectGitItem file = Item("src/b.cs", GitObjectType.Blob);
        IObjectGitItem folder = Item("src/z", GitObjectType.Tree);
        IObjectGitItem other = Item("src/A.cs", GitObjectType.Blob);

        IReadOnlyList<RevisionTreeEntry> entries = RevisionTreeWorkflow.Sort([file, folder, other], "src");

        entries.Select(entry => entry.DisplayName).Should().Equal("z", "A.cs", "b.cs");
        entries[0].Path.Should().Be("src/z");
        entries[0].IsDirectory.Should().BeTrue();
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("src", "")]
    [InlineData("src/app/ui", "src/app")]
    public void GetParentDirectory_should_return_the_enclosing_directory(string directory, string? expected)
    {
        RevisionTreeWorkflow.GetParentDirectory(directory).Should().Be(expected);
    }

    [AvaloniaFact]
    public void ShowFile_should_navigate_to_parent_and_select_the_file()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        IGitModule module = Substitute.For<IGitModule>();
        ObjectId revision = ObjectId.Parse("0123456789012345678901234567890123456789");
        IObjectGitItem file = Item("src/file.txt", GitObjectType.Blob);
        IObjectGitItem[] entries = [file];
        module.GetTree(revision, false, "src/", Arg.Any<CancellationToken>()).Returns(entries);
        RevisionFileTreePanel panel = new();
        Window window = new() { Content = panel };
        window.Show();

        try
        {
            panel.ShowFile(module, revision, "src/file.txt");
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (panel.SelectedFile is null && stopwatch.ElapsedMilliseconds < 5_000)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(10);
            }

            panel.SelectedFile?.Path.Should().Be("src/file.txt");
            module.Received(1).GetTree(revision, false, "src/", Arg.Any<CancellationToken>());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RevisionFileTreePanel_should_filter_directory_and_reveal_requested_file()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        IGitModule module = Substitute.For<IGitModule>();
        ObjectId revision = ObjectId.Parse("0123456789012345678901234567890123456789");
        IObjectGitItem[] items = [Item("Alpha.txt", GitObjectType.Blob), Item("beta.txt", GitObjectType.Blob)];
        module.GetTree(revision, false, string.Empty, Arg.Any<CancellationToken>()).Returns(items);
        RevisionFileTreePanel panel = new();
        Window window = new() { Content = panel };
        try
        {
            window.Show();
            panel.Show(module, revision);
            ListBox list = ((DockPanel)panel.Content!).Children.OfType<ListBox>().Single();
            TextBox search = ((DockPanel)panel.Content!).Children.OfType<TextBox>().Single();
            for (int i = 0; i < 500 && list.Items.Count != 2; i++)
            {
                await Task.Delay(10);
            }

            list.Items.Count.Should().Be(2);
            list.SelectedItem = list.Items.OfType<RevisionTreeEntry>().Single(entry => entry.Path == "Alpha.txt");
            int selectionChanges = 0;
            panel.SelectedFileChanged += (_, _) => selectionChanges++;
            search.Text = "ALP";
            Dispatcher.UIThread.RunJobs();
            list.Items.OfType<RevisionTreeEntry>().Select(entry => entry.Path).Should().Equal("Alpha.txt");
            panel.SelectedFile?.Path.Should().Be("Alpha.txt");
            selectionChanges.Should().Be(0);
            search.Text = "beta";
            Dispatcher.UIThread.RunJobs();
            panel.SelectedFile.Should().BeNull();
            selectionChanges.Should().Be(1);
            ContextMenu menu = list.ContextMenu ?? throw new InvalidOperationException("Tree menu was not created.");
            ((IEnumerable<MenuItem>)menu.ItemsSource!).Should().OnlyContain(action => !action.IsEnabled);
            list.Items.OfType<RevisionTreeEntry>().Select(entry => entry.Path).Should().Equal("beta.txt");
            search.Text = "not found";
            Dispatcher.UIThread.RunJobs();
            list.Items.Should().BeEmpty();
            panel.ShowFile(module, revision, "Alpha.txt");
            for (int i = 0; i < 500 && panel.SelectedFile?.Path != "Alpha.txt"; i++)
            {
                await Task.Delay(10);
            }

            search.Text.Should().BeEmpty();
            panel.SelectedFile?.Path.Should().Be("Alpha.txt");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RevisionFileTreePanel_should_clear_filter_when_navigating_directories()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        IGitModule module = Substitute.For<IGitModule>();
        ObjectId revision = ObjectId.Parse("0123456789012345678901234567890123456789");
        IObjectGitItem[] rootItems = [Item("src", GitObjectType.Tree), Item("root.txt", GitObjectType.Blob)];
        IObjectGitItem[] nestedItems = [Item("src/inside.txt", GitObjectType.Blob)];
        module.GetTree(revision, false, string.Empty, Arg.Any<CancellationToken>())
            .Returns(rootItems);
        module.GetTree(revision, false, "src/", Arg.Any<CancellationToken>())
            .Returns(nestedItems);
        RevisionFileTreePanel panel = new();
        Window window = new() { Content = panel };
        try
        {
            window.Show();
            panel.Show(module, revision);
            DockPanel root = (DockPanel)panel.Content!;
            ListBox list = root.Children.OfType<ListBox>().Single();
            TextBox search = root.Children.OfType<TextBox>().Single();
            for (int i = 0; i < 500 && list.Items.Count != 2; i++)
            {
                await Task.Delay(10);
            }

            list.Items.Count.Should().Be(2);
            search.Text = "SRC";
            Dispatcher.UIThread.RunJobs();
            list.SelectedItem = list.Items.OfType<RevisionTreeEntry>().Single();
            list.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            for (int i = 0;
                 i < 500 && !list.Items.OfType<RevisionTreeEntry>().Any(entry => entry.Path == "src/inside.txt");
                 i++)
            {
                await Task.Delay(10);
            }

            search.Text.Should().BeEmpty();
            list.Items.OfType<RevisionTreeEntry>().Select(entry => entry.Path).Should().Equal("src/inside.txt");
            search.Text = "inside";
            Dispatcher.UIThread.RunJobs();
            list.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Back });
            for (int i = 0; i < 500 && list.Items.Count != 2; i++)
            {
                await Task.Delay(10);
            }

            search.Text.Should().BeEmpty();
            list.Items.Count.Should().Be(2);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RevisionFileTreePanel_should_offer_history_and_blame_only_for_files()
    {
        RevisionFileTreePanel panel = new();
        Window window = new() { Content = panel };
        try
        {
            window.Show();
            ListBox list = panel.GetVisualDescendants().OfType<ListBox>()
                .Single(control => control.Name == "lstTreeEntries");
            ContextMenu menu = list.ContextMenu ?? throw new InvalidOperationException("Tree menu was not created.");
            MenuItem[] actions = [.. (IEnumerable<MenuItem>)menu.ItemsSource!];
            int historyRequests = 0;
            int blameRequests = 0;
            List<string> copiedPaths = [];
            List<string> copiedFullPaths = [];
            panel.FileActivated += (_, _) => historyRequests++;
            panel.BlameRequested += (_, _) => blameRequests++;
            panel.CopyPathRequested += (_, path) => copiedPaths.Add(path);
            panel.CopyFullPathRequested += (_, path) => copiedFullPaths.Add(path);
            RevisionTreeEntry folder = new("dir", "dir", GitObjectType.Tree, default);
            RevisionTreeEntry submodule = new("sub", "sub", GitObjectType.Commit, default);
            RevisionTreeEntry file = new("file.txt", "file.txt", GitObjectType.Blob, default);
            list.ItemsSource = new[] { folder, submodule, file };

            foreach (RevisionTreeEntry entry in new[] { folder, submodule })
            {
                list.SelectedItem = entry;
                actions.Take(2).Should().OnlyContain(action => !action.IsEnabled);
                actions.Skip(2).Should().OnlyContain(action => action.IsEnabled);
                actions[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                actions[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                actions[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                actions[3].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            }

            historyRequests.Should().Be(0);
            blameRequests.Should().Be(0);
            window.UpdateLayout();
            ListBoxItem container = list.ContainerFromIndex(2) as ListBoxItem
                                    ?? throw new InvalidOperationException("File item was not created.");
            Point position = container.TranslatePoint(
                                 new Point(container.Bounds.Width / 2, container.Bounds.Height / 2), window)
                             ?? throw new InvalidOperationException("File item is not visible.");
            window.MouseDown(position, MouseButton.Right);
            window.MouseUp(position, MouseButton.Right);
            list.SelectedItem.Should().Be(file);
            actions.Should().OnlyContain(action => action.IsEnabled);
            actions[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            actions[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            actions[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            actions[3].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            historyRequests.Should().Be(1);
            blameRequests.Should().Be(1);
            copiedPaths.Should().Equal("dir", "sub", "file.txt");
            copiedFullPaths.Should().Equal("dir", "sub", "file.txt");
            list.SelectedItem = null;
            actions.Should().OnlyContain(action => !action.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    private static IObjectGitItem Item(string name, GitObjectType type)
    {
        IObjectGitItem item = Substitute.For<IObjectGitItem>();
        item.Name.Returns(name);
        item.ObjectType.Returns(type);
        return item;
    }
}
