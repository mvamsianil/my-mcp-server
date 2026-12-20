using JiraGitHubMcp.ApiClients;
using ModelContextProtocol;
using Xunit;

namespace JiraGitHubMcp.Tests;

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
}
