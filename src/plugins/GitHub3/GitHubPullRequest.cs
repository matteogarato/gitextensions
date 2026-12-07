using System.Net;
using System.Text;
using Git.hub;
using GitExtensions.Extensibility.Plugins;

namespace GitExtensions.Plugins.GitHub3;

internal sealed class GitHubPullRequest(PullRequest pullRequest) : IPullRequestInformation
{
    private string? _diffData;

    private IPullRequestDiscussion? _discussion;

    public string Title
    {
        get => pullRequest.Title;
    }

    public string Body
    {
        get => pullRequest.Body;
    }

    public string Owner
    {
        get => pullRequest.User.Login;
    }

    public DateTime Created
    {
        get => pullRequest.CreatedAt;
    }

    public async Task<string> GetDiffDataAsync()
    {
        if (_diffData is null)
        {
#pragma warning disable SYSLIB0014 // 'WebRequest.Create(string)' is obsolete
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(pullRequest.DiffUrl);
#pragma warning restore SYSLIB0014 // 'WebRequest.Create(string)' is obsolete
            using WebResponse response = await request.GetResponseAsync();
            using StreamReader reader = new(response.GetResponseStream(), Encoding.UTF8);
            _diffData = await reader.ReadToEndAsync();
        }

        return _diffData;
    }

    public IHostedRepository BaseRepo
    {
        get => field ??= new GitHubRepo(pullRequest.Base.Repo);
    }

    public IHostedRepository HeadRepo
    {
        get => field ??= new GitHubRepo(pullRequest.Head.Repo);
    }

    public string BaseSha
    {
        get => pullRequest.Base.Sha;
    }

    public string HeadSha
    {
        get => pullRequest.Head.Sha;
    }

    public string BaseRef
    {
        get => pullRequest.Base.Ref;
    }

    public string HeadRef
    {
        get => pullRequest.Head.Ref;
    }

    public string Id
    {
        get => pullRequest.Number.ToString();
    }

    public string DetailedInfo
    {
        get => $"Base repo owner: {BaseRepo.Owner}\nHead repo owner: {HeadRepo.Owner}";
    }

    public string FetchBranch
    {
        get => $"pr/n{Id}_{HeadRef}";
    }

    public void Close()
    {
        pullRequest.Close();
    }

    public IPullRequestDiscussion GetDiscussion()
    {
        return _discussion ??= new GitHubPullRequestDiscussion(pullRequest);
    }
}
