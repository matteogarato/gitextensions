using GitCommands.Git;
using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitCommandsTests.Git;

partial class CommandsTests
{
    public static IEnumerable<object?[]> DeleteBranchTestData
    {
        get
        {
            const string name = "local_branch";

            // Test local branches only
            List<IGitRef> localRefs = [];
            IGitModule localGitModule = Substitute.For<IGitModule>();
            localGitModule.GetEffectiveSetting($"branch.{name}.merge").Returns(string.Empty);
            localGitModule.GetEffectiveSetting($"branch.{name}.remote").Returns(string.Empty);
            GitRef localBranchRef = new(localGitModule, ObjectId.Random(), $"refs/heads/{name}");

            localRefs.Add(localBranchRef);

            yield return [localRefs, /* force */ false, /* expected */ $"branch --delete \"{name}\""];
            yield return
            [
                localRefs, /* force */ true, /* expected */ $"branch --delete --force \"{name}\""
            ];

            // Test local and remote branches
            const string remoteName = "origin";
            string completeName = $"refs/remotes/{remoteName}/{name}";
            GitRef remoteBranchRef = SetupRawRemoteRef(name, remoteName, completeName);

            List<IGitRef> mixedRefs = [localBranchRef, remoteBranchRef];

            yield return
            [
                mixedRefs, /* force */ false, /* expected */ $"branch --delete --all \"{name}\" \"origin/{name}\""
            ];
            yield return
            [
                mixedRefs, /* force */ true, /* expected */
                $"branch --delete --force --all \"{name}\" \"origin/{name}\""
            ];

            // Test remote branches only
            List<IGitRef> remoteRefs = [remoteBranchRef];

            yield return
            [
                remoteRefs, /* force */ false, /* expected */ $"branch --delete --remotes \"origin/{name}\""
            ];
            yield return
            [
                remoteRefs, /* force */ true, /* expected */ $"branch --delete --force --remotes \"origin/{name}\""
            ];
        }
    }

    [Fact]
    public void ctor_should_throw_if_branches_is_null()
    {
        ((Action)(() => GitCommands.Git.Commands.DeleteBranch(null!, false))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ctor_should_throw_if_branches_is_empty()
    {
        ((Action)(() => GitCommands.Git.Commands.DeleteBranch([], false))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ctor_should_have_expected_values()
    {
        const string remoteName = "origin";
        const string completeName = $"refs/remotes/{remoteName}/branch_name";
        GitRef remoteBranchRef = SetupRawRemoteRef("local_branch_name", remoteName, completeName);

        IGitCommand cmd = GitCommands.Git.Commands.DeleteBranch(new IGitRef[] { remoteBranchRef }, false);

        cmd.AccessesRemote.Should().BeFalse();
        cmd.ChangesRepoState.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(DeleteBranchTestData))]
    public void Arguments_are_Expected(IReadOnlyCollection<IGitRef> branches, bool force, string expected)
    {
        IGitCommand cmd = GitCommands.Git.Commands.DeleteBranch(branches, force);
        cmd.Arguments.Should().Be(expected);
    }

    private static GitRef SetupRawRemoteRef(string localBranchName, string remoteName, string completeName)
    {
        IGitModule localGitModule = Substitute.For<IGitModule>();
        localGitModule.GetEffectiveSetting($"branch.{localBranchName}.merge").Returns(completeName);
        localGitModule.GetEffectiveSetting($"branch.{localBranchName}.remote").Returns(remoteName);
        GitRef remoteBranchRef = new(localGitModule, ObjectId.Random(), completeName, remoteName);
        return remoteBranchRef;
    }
}
