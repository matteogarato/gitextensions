using System.Text.Json.Serialization;
using GitExtensions.Extensibility.BuildServerIntegration;
using GitExtensions.Extensibility.Git;

namespace GitExtensions.Plugins.GitlabIntegration.ApiClient.Models;

public class GitlabPipeline
{
    [JsonPropertyName("id")] public int Id { get; set; }

    [JsonPropertyName("status")] public string Status { get; set; } = null!;

    [JsonPropertyName("sha")] public string Sha { get; set; } = null!;

    [JsonPropertyName("web_url")] public string WebUrl { get; set; } = null!;

    [JsonPropertyName("created_at")] public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")] public DateTime UpdatedAt { get; set; }

    public BuildInfo ToBuildInfo()
    {
        BuildInfo result = new() { Id = Id.ToString(), CommitHashList = new List<ObjectId> { ObjectId.Parse(Sha) } };

        result.Status = Status switch
        {
            "running" => BuildStatus.InProgress,
            "success" => BuildStatus.Success,
            "failed" => BuildStatus.Failure,
            "canceled" => BuildStatus.Stopped,
            _ => BuildStatus.Unknown
        };

        result.Url = WebUrl;
        result.Duration = (UpdatedAt - CreatedAt).Ticks;
        result.ShowInBuildReportTab = false;

        return result;
    }
}
