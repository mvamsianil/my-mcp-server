using System.Text.Json;
using System.Net;
using System.Text;
using JiraGitHubMcp.ApiClients;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("Confluence environment")]
public sealed class ConfluenceApiClientTests
{
    [Fact]
    public void CreateStorageBody_ProducesValidJsonAndPreservesContent()
    {
        const string text = "quoted \"text\" & <markup>";
        using var document = JsonDocument.Parse(ConfluenceApiClient.CreateStorageBody(text));
        var storage = document.RootElement
            .GetProperty("body")
            .GetProperty("storage");

        Assert.Equal(text, storage.GetProperty("value").GetString());
        Assert.Equal("storage", storage.GetProperty("representation").GetString());
    }

    [Fact]
    public async Task GetAsync_UsesConfiguredAtlassianCredentials()
    {
        using var environment = new EnvironmentVariableScope(
            ("CONFLUENCE_BASE_URL", "https://example.atlassian.net"),
            ("CONFLUENCE_EMAIL", "test@example.com"),
            ("CONFLUENCE_API_TOKEN", "test-token"));
        var handler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(TestHttpMessageHandler.JsonResponse("""{"results":[]}""")));
        using var httpClient = new HttpClient(handler);
        var client = new ConfluenceApiClient(httpClient);

        using var result = await client.GetAsync("wiki/rest/api/space", CancellationToken.None);

        Assert.Equal(0, result.RootElement.GetProperty("results").GetArrayLength());
        Assert.Equal("https://example.atlassian.net/wiki/rest/api/space", handler.Requests.Single().RequestUri!.ToString());
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("test@example.com:test-token")),
            handler.Requests.Single().Authorization);
    }
}
