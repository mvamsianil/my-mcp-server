using System.Text.Json.Nodes;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Services;
using Xunit;

namespace JiraGitHubMcp.Tests;

/// <summary>
/// Supplies test credentials and queued responses so tools can run without network access.
/// Test classes using it must join the matching "... environment" collection, because
/// environment variables are shared by the whole process.
/// </summary>
internal sealed class FakeApi : IDisposable
{
    private readonly string _baseUrl;
    private readonly EnvironmentVariableScope _environment;
    private readonly TestHttpMessageHandler _handler;
    private readonly HttpClient _httpClient;

    private FakeApi(string baseUrl, string[] responses, params (string Name, string Value)[] environment)
    {
        _baseUrl = baseUrl;
        _environment = new EnvironmentVariableScope(environment);
        var queue = new Queue<string>(responses);
        _handler = new TestHttpMessageHandler((request, _) => queue.TryDequeue(out var json)
            ? Task.FromResult(TestHttpMessageHandler.JsonResponse(json))
            : throw new InvalidOperationException($"Unexpected request: {request.Method} {request.RequestUri}"));
        _httpClient = new HttpClient(_handler);
    }

    public GitHubWorkflowService GitHub => new(new GitHubApiClient(_httpClient));

    public JiraWorkflowService Jira => new(new JiraApiClient(_httpClient));

    public ConfluenceWorkflowService Confluence => new(new ConfluenceApiClient(_httpClient));

    public static FakeApi ForGitHub(params string[] responses) => ForGitHub(allowMerge: false, responses);

    public static FakeApi ForGitHub(bool allowMerge, params string[] responses) =>
        new("https://api.github.com/", responses,
            ("GITHUB_TOKEN", "test-token"),
            ("GITHUB_ALLOW_MERGE", allowMerge ? "true" : "false"));

    public static FakeApi ForJira(params string[] responses) =>
        new("https://example.atlassian.net/rest/api/3/", responses,
            ("JIRA_BASE_URL", "https://example.atlassian.net"),
            ("JIRA_EMAIL", "test@example.com"),
            ("JIRA_API_TOKEN", "test-token"));

    public static FakeApi ForConfluence(params string[] responses) =>
        new("https://example.atlassian.net/wiki/rest/api/", responses,
            ("CONFLUENCE_BASE_URL", "https://example.atlassian.net"),
            ("CONFLUENCE_EMAIL", "test@example.com"),
            ("CONFLUENCE_API_TOKEN", "test-token"));

    /// <summary>Checks the complete, ordered list of requests, including exact JSON bodies.</summary>
    public void AssertRequests(params (HttpMethod Method, string Path, string? Body)[] expected)
    {
        Assert.Equal(
            expected.Select(item => $"{item.Method} {_baseUrl}{item.Path}"),
            _handler.Requests.Select(item => $"{item.Method} {item.RequestUri!.AbsoluteUri}"));

        foreach (var (item, request) in expected.Zip(_handler.Requests))
        {
            if (item.Body is null)
            {
                Assert.Null(request.Content);
                continue;
            }

            Assert.NotNull(request.Content);
            Assert.True(
                JsonNode.DeepEquals(JsonNode.Parse(item.Body), JsonNode.Parse(request.Content)),
                $"Expected body: {item.Body}\nActual body: {request.Content}");
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _environment.Dispose();
    }
}
