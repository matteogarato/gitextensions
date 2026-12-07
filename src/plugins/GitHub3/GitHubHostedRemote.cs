using System.Diagnostics;
using GitExtensions.Extensibility.Plugins;
using GitUIPluginInterfaces.RepositoryHosts;

namespace GitExtensions.Plugins.GitHub3;

[DebuggerDisplay("{Data}")]
internal sealed class GitHubHostedRemote(string name, string owner, string remoteRepositoryName, string url)
    : IHostedRemote
{
    private GitHubRepo? _repo;

    public IHostedRepository GetHostedRepository()
    {
        return _repo ??= new GitHubRepo(GitHub3Plugin.GitHub.GetRepository(Owner, RemoteRepositoryName))
        {
            CloneProtocol = CloneProtocol
        };
    }

    /// <summary>
    ///     Local name of the remote, 'origin'
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     Owner of the remote repository, in
    ///     git@github.com:mabako/Git.hub.git this is 'mabako'
    /// </summary>
    public string Owner { get; } = owner;

    /// <summary>
    ///     Name of the remote repository, in
    ///     git@github.com:mabako/Git.hub.git this is 'Git.hub'
    /// </summary>
    public string RemoteRepositoryName { get; } = remoteRepositoryName;

    public string RemoteUrl { get; } = url;

    public GitProtocol CloneProtocol { get; } = url.IsUrlUsingHttp() ? GitProtocol.Https : GitProtocol.Ssh;

    public string Data
    {
        get => Owner + "/" + RemoteRepositoryName;
    }

    public string DisplayData
    {
        get => Data;
    }

    public bool IsOwnedByMe
    {
        get => GitHubLoginInfo.Username == Owner;
    }

    public string GetBlameUrl(string commitHash, string fileName, int lineIndex)
    {
        return $"{GitHub3Plugin.Instance.GitHubEndpoint}/{Data}/blame/{commitHash}/{fileName}#L{lineIndex}";
    }
}
