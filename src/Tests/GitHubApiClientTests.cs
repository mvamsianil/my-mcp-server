using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Services;
using ModelContextProtocol;
using System.Text.Json;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("GitHub environment")]
public sealed class GitHubApiClientTests
{
    [Fact]
    public void RepositoryPath_FormatsOwnerAndRepository()
    {
        var path = GitHubApiClient.RepositoryPath("octo-org", "sample_repo");

        Assert.Equal("repos/octo-org/sample_repo", path);
    }

    [Theory]
    [InlineData("../owner", "repo")]
    [InlineData("owner", "repo/name")]
    public void RepositoryPath_RejectsInvalidSegments(string owner, string repository)
    {
        Assert.Throws<McpException>(() => GitHubApiClient.RepositoryPath(owner, repository));
    }

    [Fact]
    public async Task GetPullRequestStatus_ReturnsCommitStatusAndCheckRuns()
    {
        using var environment = new EnvironmentVariableScope(("GITHUB_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/pulls/42", StringComparison.Ordinal))
            {
                return Task.FromResult(TestHttpMessageHandler.JsonResponse(
                    """{"head":{"sha":"abc123"}}"""));
            }
            if (path.EndsWith("/commits/abc123/status", StringComparison.Ordinal))
            {
                return Task.FromResult(TestHttpMessageHandler.JsonResponse(
                    """{"state":"success","statuses":[]}"""));
            }
            if (path.EndsWith("/commits/abc123/check-runs", StringComparison.Ordinal))
            {
                return Task.FromResult(TestHttpMessageHandler.JsonResponse(
                    """{"total_count":1,"check_runs":[{"name":"build","status":"completed","conclusion":"success"}]}"""));
            }

            throw new InvalidOperationException($"Unexpected request path: {path}");
        });
        using var httpClient = new HttpClient(handler);
        var client = new GitHubApiClient(httpClient);
        var service = new GitHubWorkflowService(client);

        using var result = await service.GetPullRequestStatusAsync(
            "octo-org",
            "sample_repo",
            42,
            CancellationToken.None);

        Assert.Equal("success", result.RootElement.GetProperty("commitStatus").GetProperty("state").GetString());
        Assert.Equal(
            "build",
            result.RootElement.GetProperty("checkRuns").GetProperty("check_runs")[0].GetProperty("name").GetString());
        Assert.Equal(3, handler.Requests.Count);
        Assert.EndsWith("/commits/abc123/status", handler.Requests[1].RequestUri!.AbsolutePath);
        Assert.Contains("filter=latest", handler.Requests[2].RequestUri!.Query);
    }
}
