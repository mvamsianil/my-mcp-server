using System.Text.Json;
using JiraGitHubMcp.ApiClients;
using Xunit;

namespace JiraGitHubMcp.Tests;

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
}
