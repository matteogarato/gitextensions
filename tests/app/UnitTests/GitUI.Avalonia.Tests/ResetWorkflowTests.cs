using System.Diagnostics;
using System.Text;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class ResetWorkflowTests
{
    private static readonly ObjectId _id = ObjectId.Parse("0123456789abcdef0123456789abcdef01234567");
    private static readonly ObjectId _parentId = ObjectId.Parse("abcdef0123456789abcdef0123456789abcdef01");

    private static GitItemStatus CreateItem(string name, bool isNew = false)
    {
        return new GitItemStatus(name) { Staged = StagedStatus.WorkTree, IsNew = isNew, IsTracked = !isNew };
    }

    [Fact]
    public void BuildDiscardConfirmation_should_be_null_without_files()
    {
        ResetWorkflow.BuildDiscardConfirmation([]).Should().BeNull();
    }

    [Fact]
    public void BuildDiscardConfirmation_should_warn_about_deleting_new_files()
    {
        ResetWorkflow.BuildDiscardConfirmation([CreateItem("a")]).Should().NotContain("deleted");
        ResetWorkflow.BuildDiscardConfirmation([CreateItem("a"), CreateItem("b", true)]).Should().Contain("deleted").And
            .Contain("2");
    }

    [Fact]
    public void Discard_should_delete_only_when_new_files_are_selected()
    {
        var module = Substitute.For<IGitModule>();
        var resolver = Substitute.For<IFullPathResolver>();
        module.ResetChanges(default, Arg.Any<IReadOnlyList<GitItemStatus>>(), Arg.Any<bool>(), resolver,
            out Arg.Any<StringBuilder>(), null).Returns(call =>
        {
            call[4] = new StringBuilder();
            return true;
        });

        ResetWorkflow.Discard(module, [CreateItem("a")], resolver, out var output).Should().BeTrue();
        output.Should().BeEmpty();
        module.Received(1).ResetChanges(default, Arg.Any<IReadOnlyList<GitItemStatus>>(), false, resolver,
            out Arg.Any<StringBuilder>(), null);

        ResetWorkflow.Discard(module, [CreateItem("b", true)], resolver, out _);
        module.Received(1).ResetChanges(default, Arg.Any<IReadOnlyList<GitItemStatus>>(), true, resolver,
            out Arg.Any<StringBuilder>(), null);
    }

    [Fact]
    public void Discard_should_not_touch_git_without_files()
    {
        var module = Substitute.For<IGitModule>();

        ResetWorkflow.Discard(module, [], Substitute.For<IFullPathResolver>(), out _).Should().BeFalse();
        module.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public void CanResetFileToParent_should_require_a_parent_and_a_tracked_non_submodule_file()
    {
        var revision = new GitRevision(_id) { ParentIds = [_parentId] };
        var item = CreateItem("a");

        ResetWorkflow.CanResetFileToParent(revision, item).Should().BeTrue();
        ResetWorkflow.CanResetFileToParent(new GitRevision(_id), item).Should().BeFalse();
        ResetWorkflow.CanResetFileToParent(new GitRevision(_id) { ParentIds = [default] }, item).Should().BeFalse();
        ResetWorkflow.CanResetFileToParent(new GitRevision(ObjectId.WorkTreeId), item).Should().BeFalse();
        ResetWorkflow.CanResetFileToParent(revision, CreateItem("new", isNew: true)).Should().BeFalse();
        ResetWorkflow.CanResetFileToParent(revision, new GitItemStatus("untracked")).Should().BeFalse();
        ResetWorkflow.CanResetFileToParent(revision, new GitItemStatus("submodule")
        {
            IsTracked = true,
            IsSubmodule = true
        }).Should().BeFalse();
    }

    [Fact]
    public void CanResetFileToRevision_should_require_a_tracked_file_present_in_the_revision()
    {
        var revision = new GitRevision(_id);
        var item = CreateItem("a");

        ResetWorkflow.CanResetFileToRevision(revision, item).Should().BeTrue();
        ResetWorkflow.CanResetFileToRevision(new GitRevision(ObjectId.WorkTreeId), item).Should().BeFalse();
        ResetWorkflow.CanResetFileToRevision(revision, new GitItemStatus("untracked")).Should().BeFalse();
        ResetWorkflow.CanResetFileToRevision(revision, new GitItemStatus("deleted")
        {
            IsTracked = true,
            IsDeleted = true
        }).Should().BeFalse();
        ResetWorkflow.CanResetFileToRevision(revision, new GitItemStatus("submodule")
        {
            IsTracked = true,
            IsSubmodule = true
        }).Should().BeFalse();
    }

    [Fact]
    public void ResetFileToParent_should_reset_the_file_to_the_first_parent_without_deleting()
    {
        var revision = new GitRevision(_id) { ParentIds = [_parentId] };
        var item = CreateItem("a");
        var module = Substitute.For<IGitModule>();
        var resolver = Substitute.For<IFullPathResolver>();
        module.ResetChanges(_parentId, Arg.Any<IReadOnlyList<GitItemStatus>>(), false, resolver,
            out Arg.Any<StringBuilder>(), null).Returns(call =>
        {
            call[4] = new StringBuilder();
            return true;
        });

        ResetWorkflow.ResetFileToParent(module, revision, item, resolver, out string output).Should().BeTrue();
        output.Should().BeEmpty();
        module.Received(1).ResetChanges(_parentId,
            Arg.Is<IReadOnlyList<GitItemStatus>>(items => items.Count == 1 && ReferenceEquals(items[0], item)),
            false, resolver, out Arg.Any<StringBuilder>(), null);
    }

    [Fact]
    public void ResetFileToParent_should_return_module_output_as_an_error()
    {
        const string error = "The file could not be reset.";
        var revision = new GitRevision(_id) { ParentIds = [_parentId] };
        var module = Substitute.For<IGitModule>();
        var resolver = Substitute.For<IFullPathResolver>();
        module.ResetChanges(_parentId, Arg.Any<IReadOnlyList<GitItemStatus>>(), false, resolver,
            out Arg.Any<StringBuilder>(), null).Returns(call =>
        {
            call[4] = new StringBuilder(error);
            return true;
        });

        ResetWorkflow.ResetFileToParent(module, revision, CreateItem("a"), resolver, out string output).Should()
            .BeFalse();
        output.Should().Be(error);
    }

    [Fact]
    public void ResetFileToRevision_should_invert_file_status_and_keep_deletion_disabled()
    {
        var revision = new GitRevision(_id);
        GitItemStatus addedFile = new("added")
        {
            IsTracked = true,
            IsNew = true
        };
        var module = Substitute.For<IGitModule>();
        var resolver = Substitute.For<IFullPathResolver>();
        module.ResetChanges(_id, Arg.Any<IReadOnlyList<GitItemStatus>>(), false, resolver,
            out Arg.Any<StringBuilder>(), null).Returns(call =>
        {
            call[4] = new StringBuilder();
            return true;
        });

        ResetWorkflow.ResetFileToRevision(module, revision, addedFile, resolver, out string output).Should().BeTrue();
        output.Should().BeEmpty();
        module.Received(1).ResetChanges(_id,
            Arg.Is<IReadOnlyList<GitItemStatus>>(items =>
                items.Count == 1 && items[0].IsDeleted && !items[0].IsNew),
            false, resolver, out Arg.Any<StringBuilder>(), null);
    }

    [Fact]
    public void ResetAll_should_keep_untracked_files()
    {
        var module = Substitute.For<IGitModule>();
        module.ResetAllChanges(false).Returns(true);

        ResetWorkflow.ResetAll(module).Should().BeTrue();
        module.Received(1).ResetAllChanges(false);
    }

    [Fact]
    public void BuildUndoLastCommit_should_soft_reset_to_the_parent_of_head()
    {
        string arguments = ResetWorkflow.BuildUndoLastCommit();

        arguments.Should().Contain("reset --soft").And.Contain("HEAD~1");
    }

    [Fact]
    public void BuildUndoLastCommit_should_move_head_back_and_keep_commit_changes_staged()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"ge-undo-commit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git("init -q -b main");
            Git("config user.name Test");
            Git("config user.email test@example.com");
            var filePath = Path.Combine(directory, "tracked.txt");
            File.WriteAllText(filePath, "before\n");
            Git("add tracked.txt");
            Git("commit -q -m before");
            var parentCommit = Git("rev-parse HEAD");

            File.WriteAllText(filePath, "after\n");
            Git("commit -q -am after");
            Git(ResetWorkflow.BuildUndoLastCommit().ToString());

            Git("rev-parse HEAD").Should().Be(parentCommit);
            Git("diff --cached --name-only").Should().Be("tracked.txt");
            Git("diff --name-only").Should().BeEmpty();
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }

        return;

        string Git(string arguments)
        {
            using var process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true
            }) ?? throw new InvalidOperationException("Failed to start git.");
            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            process.ExitCode.Should().Be(0, process.StandardError.ReadToEnd());
            return output;
        }
    }

    [Theory]
    [InlineData(ResetMode.Soft, "--soft")]
    [InlineData(ResetMode.Mixed, "--mixed")]
    [InlineData(ResetMode.Keep, "--keep")]
    [InlineData(ResetMode.Merge, "--merge")]
    [InlineData(ResetMode.Hard, "--hard")]
    public void BuildResetTo_should_select_reset_mode_and_commit(ResetMode mode, string expectedMode)
    {
        string arguments = ResetWorkflow.BuildResetTo(new GitExtensions.Extensibility.Git.GitRevision(_id), mode);

        arguments.Should().Contain(expectedMode).And.Contain(_id.ToString());
    }

    [Fact]
    public void CanResetTo_should_reject_missing_and_artificial_revisions()
    {
        ResetWorkflow.CanResetTo(null).Should().BeFalse();
        ResetWorkflow.CanResetTo(new GitExtensions.Extensibility.Git.GitRevision(ObjectId.WorkTreeId)).Should().BeFalse();
        ResetWorkflow.CanResetTo(new GitExtensions.Extensibility.Git.GitRevision(_id)).Should().BeTrue();
    }

    [Fact]
    public void BuildResetTo_should_reset_a_real_repository_using_selected_modes()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"ge-reset-revision-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git(directory, "init -q -b main");
            Git(directory, "config user.name Test");
            Git(directory, "config user.email test@example.com");
            var filePath = Path.Combine(directory, "tracked.txt");
            File.WriteAllText(filePath, "target\n");
            Git(directory, "add tracked.txt");
            Git(directory, "commit -q -m target");
            var targetCommit = Git(directory, "rev-parse HEAD");
            File.WriteAllText(filePath, "newer\n");
            Git(directory, "commit -q -am newer");

            File.WriteAllText(filePath, "local change\n");
            Git(directory,
                ResetWorkflow.BuildResetTo(new GitExtensions.Extensibility.Git.GitRevision(ObjectId.Parse(targetCommit)),
                    ResetMode.Soft).ToString());
            Git(directory, "rev-parse HEAD").Should().Be(targetCommit);
            Git(directory, "show :tracked.txt").Should().Be("newer");
            File.ReadAllText(filePath).Should().Be("local change\n");

            Git(directory,
                ResetWorkflow.BuildResetTo(new GitExtensions.Extensibility.Git.GitRevision(ObjectId.Parse(targetCommit)),
                    ResetMode.Mixed).ToString());
            Git(directory, "rev-parse HEAD").Should().Be(targetCommit);
            Git(directory, "show :tracked.txt").Should().Be("target");
            File.ReadAllText(filePath).Should().Be("local change\n");

            Git(directory,
                ResetWorkflow.BuildResetTo(new GitExtensions.Extensibility.Git.GitRevision(ObjectId.Parse(targetCommit)),
                    ResetMode.Hard).ToString());
            Git(directory, "rev-parse HEAD").Should().Be(targetCommit);
            File.ReadAllText(filePath).Should().Be("target\n");
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }

        return;

        static string Git(string workingDirectory, string arguments)
        {
            using var process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true
            })!;
            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            process.ExitCode.Should().Be(0, process.StandardError.ReadToEnd());
            return output;
        }
    }

    [Fact]
    public void BuildResetTo_should_reject_artificial_revisions()
    {
        Action build = () =>
            ResetWorkflow.BuildResetTo(new GitExtensions.Extensibility.Git.GitRevision(ObjectId.WorkTreeId), ResetMode.Hard);

        build.Should().Throw<ArgumentException>();
    }
}
