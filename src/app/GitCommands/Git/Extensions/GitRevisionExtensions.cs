using GitRevision = GitExtensions.Extensibility.Git.GitRevision;

namespace GitCommands.Git.Extensions;

public static class GitRevisionExtensions
{
    public static bool IsArtificial(this string? sha1)
    {
        return sha1 is GitRevision.WorkTreeGuid or GitRevision.IndexGuid or GitRevision.CombinedDiffGuid;
    }
}
