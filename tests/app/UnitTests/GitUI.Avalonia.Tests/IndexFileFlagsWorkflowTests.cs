using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class IndexFileFlagsWorkflowTests
{
    [Fact]
    public void GetEligibleFiles_should_exclude_untracked_files_and_submodules()
    {
        GitItemStatus tracked = GitItemStatus.GetDefaultStatus("tracked.txt");
        tracked.IsTracked = true;
        GitItemStatus untracked = GitItemStatus.GetDefaultStatus("untracked.txt");
        untracked.IsTracked = false;
        GitItemStatus submodule = GitItemStatus.GetDefaultStatus("submodule");
        submodule.IsTracked = true;
        submodule.IsSubmodule = true;

        IndexFileFlagsWorkflow.GetEligibleFiles([tracked, untracked, submodule]).Should().Equal(tracked);
    }

    [Theory]
    [InlineData(WorkingTreeFileFlag.AssumeUnchanged)]
    [InlineData(WorkingTreeFileFlag.SkipWorktree)]
    public void Apply_should_ignore_items_that_cannot_have_index_flags(WorkingTreeFileFlag flag)
    {
        IGitModule module = Substitute.For<IGitModule>();
        GitItemStatus untracked = GitItemStatus.GetDefaultStatus("untracked.txt");
        untracked.IsTracked = false;

        (bool Succeeded, string Output) result = IndexFileFlagsWorkflow.Apply(module, [untracked], flag, true);

        result.Succeeded.Should().BeTrue();
        result.Output.Should().BeEmpty();
        module.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData(WorkingTreeFileFlag.AssumeUnchanged)]
    [InlineData(WorkingTreeFileFlag.SkipWorktree)]
    public void Apply_should_update_the_requested_flag(WorkingTreeFileFlag flag)
    {
        IGitModule module = Substitute.For<IGitModule>();
        GitItemStatus tracked = GitItemStatus.GetDefaultStatus("tracked.txt");
        tracked.IsTracked = true;
        IReadOnlyList<GitItemStatus> files = [tracked];
        module.AssumeUnchangedFiles(Arg.Any<IReadOnlyList<GitItemStatus>>(), true, out Arg.Any<string>())
            .Returns(call =>
            {
                call[2] = string.Empty;
                return true;
            });
        module.SkipWorktreeFiles(Arg.Any<IReadOnlyList<GitItemStatus>>(), true, out Arg.Any<string>())
            .Returns(call =>
            {
                call[2] = string.Empty;
                return true;
            });

        (bool Succeeded, string Output) result = IndexFileFlagsWorkflow.Apply(module, files, flag, true);

        result.Succeeded.Should().BeTrue();
        result.Output.Should().BeEmpty();
        if (flag == WorkingTreeFileFlag.AssumeUnchanged)
        {
            module.Received(1).AssumeUnchangedFiles(
                Arg.Is<IReadOnlyList<GitItemStatus>>(items => items.SequenceEqual(files)), true, out Arg.Any<string>());
            module.DidNotReceive().SkipWorktreeFiles(
                Arg.Any<IReadOnlyList<GitItemStatus>>(), true, out Arg.Any<string>());
        }
        else
        {
            module.Received(1).SkipWorktreeFiles(
                Arg.Is<IReadOnlyList<GitItemStatus>>(items => items.SequenceEqual(files)), true, out Arg.Any<string>());
            module.DidNotReceive().AssumeUnchangedFiles(
                Arg.Any<IReadOnlyList<GitItemStatus>>(), true, out Arg.Any<string>());
        }
    }
}
