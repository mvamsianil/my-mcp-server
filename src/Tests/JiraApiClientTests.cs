using System.Text.Json;
using JiraGitHubMcp.ApiClients;
using ModelContextProtocol;
using Xunit;

namespace JiraGitHubMcp.Tests;

public sealed class JiraApiClientTests
{
    [Fact]
    public async Task SearchIssues_RejectsEmptyJql()
    {
        var client = new JiraApiClient(new HttpClient());

        await Assert.ThrowsAsync<McpException>(
            () => client.SearchIssuesAsync(" ", 25, CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task SearchIssues_RejectsResultCountOutsideSupportedRange(int maxResults)
    {
        var client = new JiraApiClient(new HttpClient());

        await Assert.ThrowsAsync<McpException>(
            () => client.SearchIssuesAsync("project = DEMO", maxResults, CancellationToken.None));
    }

    [Fact]
    public async Task GetIssue_RejectsMalformedIssueKey()
    {
        var client = new JiraApiClient(new HttpClient());

        await Assert.ThrowsAsync<McpException>(
            () => client.GetIssueAsync("not-an-issue-key", CancellationToken.None));
    }

    [Fact]
    public void CreateAdfDocument_PreservesParagraphBoundaries()
    {
        var document = JsonSerializer.SerializeToElement(
            JiraApiClient.CreateAdfDocument("first\r\n\r\nthird"));
        var paragraphs = document.GetProperty("content");

        Assert.Equal("doc", document.GetProperty("type").GetString());
        Assert.Equal(3, paragraphs.GetArrayLength());
        Assert.Equal(
            "first",
            paragraphs[0].GetProperty("content")[0].GetProperty("text").GetString());
        Assert.Empty(paragraphs[1].GetProperty("content").EnumerateArray());
        Assert.Equal(
            "third",
            paragraphs[2].GetProperty("content")[0].GetProperty("text").GetString());
    }
}
