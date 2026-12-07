using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO.Abstractions;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GitCommands.Git;
using GitExtensions.Extensibility.Git;
using GitExtUtils;
using GitUI.CommandsDialogs;
using GitUI.Editor;
using Microsoft.VisualStudio.Threading;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class CompareRevisionsWindowTests
{
    [Fact]
    public void FormatFile_should_prefix_status_letter_and_show_rename()
    {
        CompareRevisionsWindow.FormatFile(new GitItemStatus("a.txt") { IsNew = true }).Should().Be("A  a.txt");
        CompareRevisionsWindow.FormatFile(new GitItemStatus("b.txt") { IsChanged = true }).Should().Be("M  b.txt");
        CompareRevisionsWindow.FormatFile(new GitItemStatus("new.txt") { IsRenamed = true, OldName = "old.txt" })
            .Should().Be("R  old.txt -> new.txt");
    }

    [AvaloniaFact]
    public void CompareRevisionsWindow_should_reject_an_artificial_baseline()
    {
        IGitModule module = Substitute.For<IGitModule>();
        Action create = () => _ = new CompareRevisionsWindow(module, new GitRevision(ObjectId.IndexId));
        create.Should().Throw<ArgumentException>().WithParameterName("revision");
    }

    [AvaloniaFact]
    public async Task CompareRevisionsWindow_should_compare_a_commit_with_the_complete_working_tree()
    {
        InitializeUi();
        using TestRepository repository = new();
        repository.Write("both.txt", "original\n");
        repository.Write("deleted.txt", "deleted original\n");
        repository.Write("staged-delete.txt", "staged deletion\n");
        repository.Write("historical.txt", "historical original\n");
        repository.Write("old name.txt", "renamed content\n");
        repository.Git("add .");
        repository.Git("commit -q -m original");
        GitRevision revision = new(ObjectId.Parse(repository.Git("rev-parse HEAD")));
        repository.Write("historical.txt", "committed later\n");
        repository.Git("commit -q -am later");
        repository.Write("both.txt", "staged version\n");
        repository.Write("added.txt", "staged addition\n");
        repository.Git("add both.txt added.txt");
        repository.Git("rm -q staged-delete.txt");
        repository.Git("mv \"old name.txt\" \"new name.txt\"");
        repository.Write("both.txt", "working version\n");
        File.Delete(Path.Combine(repository.Directory, "deleted.txt"));
        repository.Write("untracked file.txt", "untracked contents\n");
        repository.Write(".git/info/exclude", "ignored.txt\n");
        repository.Write("ignored.txt", "ignored contents\n");
        CompareRevisionsWindow window = new(repository.Module, revision);
        try
        {
            window.Show();
            ListBox list = window.GetVisualDescendants().OfType<ListBox>()
                .Single(control => control.Name == "lstCompareFiles");
            FileViewer viewer = window.GetVisualDescendants().OfType<FileViewer>().Single();
            await WaitUntilAsync(() => list.Items.Count == 7);
            list.Items.OfType<GitItemStatus>().Select(item => CompareRevisionsWindow.FormatFile(item))
                .Should().BeEquivalentTo("M  both.txt", "D  deleted.txt", "D  staged-delete.txt",
                    "M  historical.txt", "A  added.txt", "A  untracked file.txt", "R  old name.txt -> new name.txt");

            await SelectAndExpectAsync(list, viewer, "both.txt", "+working version");
            viewer.Text.Should().Contain("-original").And.NotContain("+staged version");
            await SelectAndExpectAsync(list, viewer, "deleted.txt", "-deleted original");
            await SelectAndExpectAsync(list, viewer, "staged-delete.txt", "-staged deletion");
            await SelectAndExpectAsync(list, viewer, "added.txt", "+staged addition");
            await SelectAndExpectAsync(list, viewer, "historical.txt", "+committed later");
            await SelectAndExpectAsync(list, viewer, "untracked file.txt", "+untracked contents");
            await SelectAndExpectAsync(list, viewer, "new name.txt", "rename from old name.txt");

            repository.Write("both.txt", "new working version\n");
            await SelectAndExpectAsync(list, viewer, "deleted.txt", "-deleted original");
            await SelectAndExpectAsync(list, viewer, "both.txt", "+new working version");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CompareRevisionsWindow_should_preserve_commit_comparisons_and_show_git_errors()
    {
        InitializeUi();
        using TestRepository repository = new();
        repository.Write("file.txt", "first\n");
        repository.Git("add .");
        repository.Git("commit -q -m first");
        GitRevision first = new(ObjectId.Parse(repository.Git("rev-parse HEAD")));
        repository.Write("file.txt", "second\n");
        repository.Git("commit -q -am second");
        GitRevision second = new(ObjectId.Parse(repository.Git("rev-parse HEAD")));
        repository.Write("file.txt", "working\n");
        CompareRevisionsWindow window = new(repository.Module, first, second);
        try
        {
            window.Show();
            ListBox list = window.GetVisualDescendants().OfType<ListBox>()
                .Single(control => control.Name == "lstCompareFiles");
            FileViewer viewer = window.GetVisualDescendants().OfType<FileViewer>().Single();
            await WaitUntilAsync(() => viewer.Text.Contains("+second", StringComparison.Ordinal));
            viewer.Text.Should().NotContain("+working");
            list.Items.Count.Should().Be(1);
        }
        finally
        {
            window.Close();
        }

        GitRevision missing = new(ObjectId.Parse("1234567890123456789012345678901234567890"));
        CompareRevisionsWindow errorWindow = new(repository.Module, missing);
        try
        {
            errorWindow.Show();
            TextBlock status = errorWindow.GetVisualDescendants().OfType<TextBlock>()
                .Single(control => control.Name == "lblCompareStatus");
            await WaitUntilAsync(() => status.Text?.Contains("fatal:", StringComparison.OrdinalIgnoreCase) == true);
        }
        finally
        {
            errorWindow.Close();
        }
    }

    [AvaloniaFact]
    public async Task CompareRevisionsWindow_should_cancel_file_loading_on_close()
    {
        InitializeUi();
        IGitModule module = Substitute.For<IGitModule>();
        TaskCompletionSource<CancellationToken> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        module.GetDiffFilesWithSubmodulesStatus(Arg.Any<ObjectId>(), Arg.Any<ObjectId>(), Arg.Any<ObjectId>(),
                Arg.Any<bool>(), Arg.Any<UntrackedFilesMode>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                CancellationToken token = call.Arg<CancellationToken>();
                TaskCompletionSource cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
                using CancellationTokenRegistration registration = token.Register(() => cancelled.TrySetResult());
                started.TrySetResult(token);
                cancelled.Task.Wait(TimeSpan.FromSeconds(5));
                token.ThrowIfCancellationRequested();
                return [];
            });
        CompareRevisionsWindow window = new(module,
            new GitRevision(ObjectId.Parse("1234567890123456789012345678901234567890")));
        try
        {
            window.Show();
            CancellationToken token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            window.Close();
            token.IsCancellationRequested.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CompareRevisionsWindow_should_cancel_obsolete_diffs_and_show_patch_errors()
    {
        InitializeUi();
        IGitModule module = Substitute.For<IGitModule>();
        GitItemStatus first = new("first.txt") { IsTracked = true };
        GitItemStatus second = new("second.txt") { IsTracked = true };
        module.GetDiffFilesWithSubmodulesStatus(Arg.Any<ObjectId>(), Arg.Any<ObjectId>(), Arg.Any<ObjectId>(),
                Arg.Any<bool>(), Arg.Any<UntrackedFilesMode>(), Arg.Any<CancellationToken>())
            .Returns([first, second]);
        TaskCompletionSource<CancellationToken> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        module.GetSingleDiffAsync(Arg.Any<ObjectId>(), Arg.Any<ObjectId>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string>(), Arg.Any<Encoding>(), Arg.Any<bool>(), Arg.Any<bool>(),
                Arg.Any<bool>(), Arg.Any<IGitCommandConfiguration>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (call.ArgAt<string>(2) == "second.txt")
                {
                    return Task.FromResult<(Patch?, string?)>((null, "diff failed"));
                }

                CancellationToken token = call.Arg<CancellationToken>();
                started.TrySetResult(token);
                return WaitForCancellationAsync(token);
            });
        CompareRevisionsWindow window = new(module,
            new GitRevision(ObjectId.Parse("1234567890123456789012345678901234567890")));
        try
        {
            window.Show();
            CancellationToken firstToken = await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            ListBox list = window.GetVisualDescendants().OfType<ListBox>()
                .Single(control => control.Name == "lstCompareFiles");
            FileViewer viewer = window.GetVisualDescendants().OfType<FileViewer>().Single();
            list.SelectedItem = second;
            await WaitUntilAsync(() => viewer.Text == "diff failed");
            firstToken.IsCancellationRequested.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    private static void InitializeUi()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
    }

    private static async Task<(Patch? Patch, string? Error)> WaitForCancellationAsync(
        CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return (null, "obsolete");
    }

    private static async Task SelectAndExpectAsync(ListBox list, FileViewer viewer, string path, string expected)
    {
        list.SelectedItem = list.Items.OfType<GitItemStatus>().Single(item => item.Name == path);
        await WaitUntilAsync(() => viewer.Text.Contains(expected, StringComparison.Ordinal));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (int i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        condition().Should().BeTrue();
    }

    private sealed class TestRepository : IDisposable
    {
        private readonly ServiceContainer _services = new();

        public TestRepository()
        {
            Directory = Path.Combine(Environment.CurrentDirectory, $"compare-revisions-test-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(Directory);
            GitExtUtils.ServiceContainerRegistry.RegisterServices(_services);
            FileSystem fileSystem = new();
            _services.AddService<IFileSystem>(fileSystem);
            _services.AddService<IGitDirectoryResolver>(new GitDirectoryResolver(fileSystem));
            GitCommands.ServiceContainerRegistry.RegisterServices(_services);
            ServiceContainerRegistry.RegisterServices(_services);
            Module = new GitModule(_services.GetRequiredService<IGitExecutorProvider>(), Directory);
            Git("init -q -b main");
            Git("config user.name t");
            Git("config user.email t@example.com");
        }

        public string Directory { get; }

        public GitModule Module { get; }

        public void Dispose()
        {
            _services.Dispose();
            foreach (string file in System.IO.Directory.EnumerateFiles(Directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            System.IO.Directory.Delete(Directory, true);
        }

        public string Git(string arguments)
        {
            using Process process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = Directory, RedirectStandardOutput = true, RedirectStandardError = true
            }) ?? throw new InvalidOperationException("Could not start git.");
            string output = process.StandardOutput.ReadToEnd().Trim();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            process.ExitCode.Should().Be(0, error);
            return output;
        }

        public void Write(string name, string content)
        {
            File.WriteAllText(Path.Combine(Directory, name), content);
        }
    }
}
