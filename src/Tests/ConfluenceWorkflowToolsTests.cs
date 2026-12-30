using JiraGitHubMcp.Tools;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("Confluence environment")]
public sealed class ConfluenceWorkflowToolsTests
{
    private const string Response = """{"id":"100"}""";

    [Fact]
    public async Task confluence_search_SendsEscapedCqlAndLimit()
    {
        using var api = FakeApi.ForConfluence(Response);

        var result = await ConfluenceWorkflowTools.Search(api.Confluence, "type = page", CancellationToken.None, 10);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "content/search?cql=type%20%3D%20page&limit=10&expand=content.space", null));
    }

    [Fact]
    public async Task confluence_list_spaces_UsesDefaultLimit()
    {
        using var api = FakeApi.ForConfluence(Response);

        var result = await ConfluenceWorkflowTools.ListSpaces(api.Confluence, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "space?limit=25&expand=permissions", null));
    }

    [Fact]
    public async Task confluence_get_page_RequestsStorageContent()
    {
        using var api = FakeApi.ForConfluence(Response);

        var result = await ConfluenceWorkflowTools.GetPage(api.Confluence, "100", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "content/100?expand=body.storage,version,space,history", null));
    }

    [Fact]
    public async Task confluence_create_page_PostsPageUnderParent()
    {
        using var api = FakeApi.ForConfluence(Response);

        var result = await ConfluenceWorkflowTools.CreatePage(
            api.Confluence, "ENG", "Guide", "<p>Hello</p>", "99", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "content", """
            {"type":"page","title":"Guide","space":{"key":"ENG"},"ancestors":[{"id":"99"}],
             "body":{"storage":{"value":"<p>Hello</p>","representation":"storage"}}}
            """));
    }

    [Fact]
    public async Task confluence_update_page_IncrementsCurrentVersion()
    {
        using var api = FakeApi.ForConfluence("""{"version":{"number":7}}""", Response);

        var result = await ConfluenceWorkflowTools.UpdatePage(
            api.Confluence, "100", "Guide", "<p>New</p>", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests(
            (HttpMethod.Get, "content/100?expand=version", null),
            (HttpMethod.Put, "content/100", """
                {"type":"page","title":"Guide","version":{"number":8},
                 "body":{"storage":{"value":"<p>New</p>","representation":"storage"}}}
                """));
    }

    [Fact]
    public async Task confluence_add_comment_HtmlEncodesText()
    {
        using var api = FakeApi.ForConfluence(Response);

        var result = await ConfluenceWorkflowTools.AddComment(api.Confluence, "100", "a < b", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "content", """
            {"type":"comment","container":{"id":"100","type":"page"},
             "body":{"storage":{"value":"<p>a &lt; b</p>","representation":"storage"}}}
            """));
    }
}
