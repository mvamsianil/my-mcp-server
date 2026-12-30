using System.ComponentModel;
using JiraGitHubMcp.Services;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class ConfluenceWorkflowTools
{
    [McpServerTool(Name = "confluence_search", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Searches Confluence content using CQL.")]
    public static async Task<string> Search(ConfluenceWorkflowService confluence, string cql, CancellationToken cancellationToken, int maxResults = 25)
    {
        using var result = await confluence.SearchAsync(cql, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_list_spaces", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Lists Confluence spaces visible to the authenticated account.")]
    public static async Task<string> ListSpaces(ConfluenceWorkflowService confluence, CancellationToken cancellationToken, int maxResults = 25)
    {
        using var result = await confluence.ListSpacesAsync(maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_get_page", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Gets a Confluence page, including storage-format content.")]
    public static async Task<string> GetPage(ConfluenceWorkflowService confluence, string pageId, CancellationToken cancellationToken)
    {
        using var result = await confluence.GetPageAsync(pageId, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_create_page", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Creates a Confluence page in a space.")]
    public static async Task<string> CreatePage(
        ConfluenceWorkflowService confluence,
        string spaceKey,
        string title,
        [Description("Confluence storage-format HTML content.")] string storageHtml,
        [Description("Optional parent page ID.")] string? parentPageId,
        CancellationToken cancellationToken)
    {
        using var result = await confluence.CreatePageAsync(spaceKey, title, storageHtml, parentPageId, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_update_page", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Updates a Confluence page title and storage-format content.")]
    public static async Task<string> UpdatePage(
        ConfluenceWorkflowService confluence,
        string pageId,
        string title,
        [Description("Confluence storage-format HTML content.")] string storageHtml,
        CancellationToken cancellationToken)
    {
        using var result = await confluence.UpdatePageAsync(pageId, title, storageHtml, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "confluence_add_comment", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Adds a comment to a Confluence page.")]
    public static async Task<string> AddComment(ConfluenceWorkflowService confluence, string pageId, string comment, CancellationToken cancellationToken)
    {
        using var result = await confluence.AddCommentAsync(pageId, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }
}
