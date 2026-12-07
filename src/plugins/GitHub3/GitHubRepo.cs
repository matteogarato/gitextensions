using Git.hub;
using GitExtensions.Extensibility.Plugins;

namespace GitExtensions.Plugins.GitHub3;

public class GitHubRepo(Repository repo) : IHostedRepository
{
    private Repository _repo = repo;

    public string? Owner
    {
        get => _repo.Owner?.Login;
    }

    public string Name
    {
        get => _repo.Name;
    }

    public string Description
    {
        get => _repo.Description;
    }

    public bool IsAFork
    {
        get => _repo.Fork;
    }

    public bool IsMine
    {
        get => Owner == GitHubLoginInfo.Username;
    }

    public bool IsPrivate
    {
        get => _repo.Private;
    }

    public int Forks
    {
        get => _repo.Forks;
    }

    public string Homepage
    {
        get => _repo.Homepage;
    }

    public string? ParentUrl
    {
        get
        {
            if (!_repo.Fork)
            {
                return null;
            }

            if (!_repo.Detailed)
            {
                if (_repo.Organization is not null)
                {
                    return null;
                }

                _repo = GitHub3Plugin.GitHub.GetRepository(Owner, Name);
            }

            return CloneProtocol == GitProtocol.Ssh ? _repo.Parent?.SshUrl : _repo.Parent?.CloneUrl;
        }
    }

    public string? ParentOwner
    {
        get
        {
            if (!_repo.Fork)
            {
                return null;
            }

            if (!_repo.Detailed)
            {
                if (_repo.Organization is not null)
                {
                    return null;
                }

                _repo = GitHub3Plugin.GitHub.GetRepository(Owner, Name);
            }

            return _repo.Parent?.Owner.Login;
        }
    }

    public string CloneUrl
    {
        get => CloneProtocol == GitProtocol.Ssh ? _repo.SshUrl : _repo.CloneUrl;
    }

    public IReadOnlyList<IHostedBranch> GetBranches()
    {
        return _repo.GetBranches()
            .Select(branch => new GitHubBranch(branch))
            .OrderBy(branch => branch.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string GetDefaultBranch()
    {
        return _repo.GetDefaultBranch();
    }

    public IHostedRepository Fork()
    {
        return new GitHubRepo(_repo.CreateFork());
    }

    public IReadOnlyList<IPullRequestInformation> GetPullRequests()
    {
        IReadOnlyList<PullRequest>? pullRequests = _repo?.GetPullRequests();

        if (pullRequests is not null)
        {
            return pullRequests
                .Select(pr => new GitHubPullRequest(pr))
                .ToList();
        }

        return [];
    }

    public int CreatePullRequest(string myBranch, string remoteBranch, string title, string body)
    {
        PullRequest? pullRequest =
            _repo.CreatePullRequest(GitHubLoginInfo.Username + ":" + myBranch, remoteBranch, title, body);

        if (pullRequest?.Number is not > 0)
        {
            throw new Exception("Failed to create pull request.");
        }

        return pullRequest.Number;
    }

    public GitProtocol CloneProtocol { get; set; } = GitProtocol.Ssh;

    public IReadOnlyList<GitProtocol> SupportedCloneProtocols { get; set; } =
        new[] { GitProtocol.Ssh, GitProtocol.Https };

    public override string ToString()
    {
        return $"{Owner}/{Name}";
    }
}
