using Git.hub;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Plugins;

namespace GitExtensions.Plugins.GitHub3;

internal sealed class GitHubBranch(Branch branch) : IHostedBranch
{
    public string Name { get; } = branch.Name;
    public ObjectId Sha { get; } = ObjectId.Parse(branch.Commit.Sha);
}
