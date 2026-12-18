using System.ComponentModel;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Services;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class ConfluenceWorkflowTools
{
    [McpServerTool(Name = "confluence_search", ReadOnly = true)]
    [Description("Searches Confluence content using CQL.")]
    public static async Task<string> Search(ConfluenceApiClient confluence, string cql, CancellationToken cancellationToken, int maxResults = 25)
    {
        using var result = await new ConfluenceWorkflowService(confluence).SearchAsync(cql, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_list_spaces", ReadOnly = true)]
    [Description("Lists Confluence spaces visible to the authenticated account.")]
    public static async Task<string> ListSpaces(ConfluenceApiClient confluence, CancellationToken cancellationToken, int maxResults = 25)
    {
        using var result = await new ConfluenceWorkflowService(confluence).ListSpacesAsync(maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_get_page", ReadOnly = true)]
    [Description("Gets a Confluence page, including storage-format content.")]
    public static async Task<string> GetPage(ConfluenceApiClient confluence, string pageId, CancellationToken cancellationToken)
    {
        using var result = await new ConfluenceWorkflowService(confluence).GetPageAsync(pageId, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_create_page", Destructive = true)]
    [Description("Creates a Confluence page in a space.")]
    public static async Task<string> CreatePage(
        ConfluenceApiClient confluence,
        string spaceKey,
        string title,
        [Description("Confluence storage-format HTML content.")] string storageHtml,
        [Description("Optional parent page ID.")] string? parentPageId,
        CancellationToken cancellationToken)
    {
        using var result = await new ConfluenceWorkflowService(confluence).CreatePageAsync(spaceKey, title, storageHtml, parentPageId, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_update_page", Destructive = true)]
    [Description("Updates a Confluence page title and storage-format content.")]
    public static async Task<string> UpdatePage(
        ConfluenceApiClient confluence,
        string pageId,
        string title,
        [Description("Confluence storage-format HTML content.")] string storageHtml,
        CancellationToken cancellationToken)
    {
        using var result = await new ConfluenceWorkflowService(confluence).UpdatePageAsync(pageId, title, storageHtml, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_add_comment", Destructive = true)]
    [Description("Adds a comment to a Confluence page.")]
    public static async Task<string> AddComment(ConfluenceApiClient confluence, string pageId, string comment, CancellationToken cancellationToken)
    {
        using var result = await new ConfluenceWorkflowService(confluence).AddCommentAsync(pageId, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }
}
