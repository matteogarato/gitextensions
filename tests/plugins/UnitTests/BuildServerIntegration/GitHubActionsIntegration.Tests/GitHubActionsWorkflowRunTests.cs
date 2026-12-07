using GitExtensions.Extensibility.BuildServerIntegration;
using GitExtensions.Extensibility.Git;
using GitExtensions.Plugins.GitHubActionsIntegration.ApiClient.Models;

namespace GitHubActionsIntegrationTests;

public class GitHubActionsWorkflowRunTests
{
    private const string _testSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public void ToBuildInfo_should_map_success_correctly()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "success");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Success);
        result.Id.Should().Be("42");
        result.CommitHashList.Should().HaveCount(1);
        result.CommitHashList[0].Should().Be(ObjectId.Parse(_testSha));
        result.Url.Should().Be("https://github.com/owner/repo/actions/runs/42");
        result.ShowInBuildReportTab.Should().BeFalse();
    }

    [Fact]
    public void ToBuildInfo_should_map_failure_correctly()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "failure");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Failure);
    }

    [Fact]
    public void ToBuildInfo_should_map_cancelled_to_stopped()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "cancelled");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Stopped);
    }

    [Fact]
    public void ToBuildInfo_should_map_in_progress_correctly()
    {
        GitHubActionsWorkflowRun run = CreateRun("in_progress", null);

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.InProgress);
    }

    [Fact]
    public void ToBuildInfo_should_map_queued_to_in_progress()
    {
        GitHubActionsWorkflowRun run = CreateRun("queued", null);

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.InProgress);
    }

    [Fact]
    public void ToBuildInfo_should_map_timed_out_to_failure()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "timed_out");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Failure);
    }

    [Fact]
    public void ToBuildInfo_should_map_action_required_to_unstable()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "action_required");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Unstable);
    }

    [Fact]
    public void ToBuildInfo_should_map_skipped_to_success()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "skipped");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Success);
    }

    [Fact]
    public void ToBuildInfo_should_map_neutral_to_success()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "neutral");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Success);
    }

    [Fact]
    public void ToBuildInfo_should_map_stale_to_unstable()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "stale");

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.Unstable);
    }

    [Theory]
    [InlineData("waiting")]
    [InlineData("pending")]
    [InlineData("requested")]
    public void ToBuildInfo_should_map_pending_statuses_to_in_progress(string status)
    {
        GitHubActionsWorkflowRun run = CreateRun(status, null);

        BuildInfo result = run.ToBuildInfo();

        result.Status.Should().Be(BuildStatus.InProgress);
    }

    [Fact]
    public void ToBuildInfo_should_format_description()
    {
        GitHubActionsWorkflowRun run = CreateRun("completed", "success");
        run.Name = "CI Build";
        run.RunNumber = 123;

        BuildInfo result = run.ToBuildInfo();

        result.Description.Should().Be("CI Build #123 (success)");
    }

    private static GitHubActionsWorkflowRun CreateRun(string status, string? conclusion)
    {
        DateTime now = DateTime.UtcNow;
        return new GitHubActionsWorkflowRun
        {
            Id = 42,
            Name = "Build",
            HeadSha = _testSha,
            HeadBranch = "main",
            Status = status,
            Conclusion = conclusion,
            HtmlUrl = "https://github.com/owner/repo/actions/runs/42",
            CreatedAt = now.AddMinutes(-5),
            UpdatedAt = now,
            RunStartedAt = now.AddMinutes(-5),
            RunNumber = 1,
            RunAttempt = 1,
            Event = "push",
            DisplayTitle = "Test commit"
        };
    }
}
