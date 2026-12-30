using System.Text.Json;
using System.Net;
using System.Text;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Services;
using ModelContextProtocol;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("Jira environment")]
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

    [Fact]
    public async Task UpdateIssue_AcceptsSuccessfulEmptyResponse()
    {
        using var environment = new EnvironmentVariableScope(
            ("JIRA_BASE_URL", "https://example.atlassian.net"),
            ("JIRA_EMAIL", "test@example.com"),
            ("JIRA_API_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                Content = new StringContent(string.Empty)
            }));
        using var httpClient = new HttpClient(handler);
        var client = new JiraApiClient(httpClient);

        using var result = await client.UpdateIssueAsync(
            "DEMO-1",
            new { summary = "Updated summary" },
            CancellationToken.None);

        Assert.Equal(JsonValueKind.Object, result.RootElement.ValueKind);
        Assert.Equal("https://example.atlassian.net/rest/api/3/issue/DEMO-1", handler.Requests.Single().RequestUri!.ToString());
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("test@example.com:test-token")),
            handler.Requests.Single().Authorization);
    }

    [Fact]
    public async Task TransitionIssue_AcceptsSuccessfulEmptyResponse()
    {
        using var environment = new EnvironmentVariableScope(
            ("JIRA_BASE_URL", "https://example.atlassian.net"),
            ("JIRA_EMAIL", "test@example.com"),
            ("JIRA_API_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((request, _) =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return Task.FromResult(TestHttpMessageHandler.JsonResponse(
                    """{"transitions":[{"id":"31","name":"Start Progress"}]}"""));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                Content = new StringContent(string.Empty)
            });
        });
        using var httpClient = new HttpClient(handler);
        var client = new JiraApiClient(httpClient);

        using var result = await client.TransitionIssueAsync(
            "DEMO-1",
            "Start Progress",
            CancellationToken.None);

        Assert.Equal(JsonValueKind.Object, result.RootElement.ValueKind);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(HttpMethod.Post, handler.Requests[1].Method);
        Assert.Contains("/transitions", handler.Requests[1].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task SearchIssues_ReportsApiErrors()
    {
        using var environment = new EnvironmentVariableScope(
            ("JIRA_BASE_URL", "https://example.atlassian.net"),
            ("JIRA_EMAIL", "test@example.com"),
            ("JIRA_API_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("permission denied")
            }));
        using var httpClient = new HttpClient(handler);
        var client = new JiraApiClient(httpClient);

        var exception = await Assert.ThrowsAsync<McpException>(
            () => client.SearchIssuesAsync("project = DEMO", 10, CancellationToken.None));

        Assert.Contains("HTTP 403", exception.Message);
        Assert.Contains("permission denied", exception.Message);
    }

    [Fact]
    public async Task JiraWorkflowService_ClearsAssigneeWithNull()
    {
        using var environment = new EnvironmentVariableScope(
            ("JIRA_BASE_URL", "https://example.atlassian.net"),
            ("JIRA_EMAIL", "test@example.com"),
            ("JIRA_API_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                Content = new StringContent(string.Empty)
            }));
        using var httpClient = new HttpClient(handler);
        var service = new JiraWorkflowService(new JiraApiClient(httpClient));

        using var result = await service.UpdateAssigneeAsync("DEMO-1", null, CancellationToken.None);
        using var requestBody = JsonDocument.Parse(handler.Requests.Single().Content!);

        Assert.Equal(
            JsonValueKind.Null,
            requestBody.RootElement.GetProperty("fields").GetProperty("assignee").ValueKind);
        Assert.Equal(JsonValueKind.Object, result.RootElement.ValueKind);
    }
}
