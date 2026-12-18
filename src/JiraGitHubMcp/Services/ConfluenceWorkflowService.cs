using System.Text.Json;
using System.Text.RegularExpressions;
using JiraGitHubMcp.ApiClients;
using ModelContextProtocol;

namespace JiraGitHubMcp.Services;

public sealed class ConfluenceWorkflowService(ConfluenceApiClient confluence)
{
    public async Task<JsonDocument> SearchAsync(
        string cql,
        int maxResults,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(cql) || cql.Length > 2000)
        {
            throw new McpException("Confluence CQL must contain 1 to 2,000 characters.");
        }
        if (maxResults is < 1 or > 100)
        {
            throw new McpException("maxResults must be between 1 and 100.");
        }

        var path = $"wiki/rest/api/content/search?cql={Uri.EscapeDataString(cql)}&limit={maxResults}&expand=content.space";
        return await confluence.GetAsync(path, cancellationToken);
    }

    public async Task<JsonDocument> ListSpacesAsync(
        int maxResults,
        CancellationToken cancellationToken)
    {
        if (maxResults is < 1 or > 250)
        {
            throw new McpException("maxResults must be between 1 and 250.");
        }
        return await confluence.GetAsync(
            $"wiki/rest/api/space?limit={maxResults}&expand=permissions",
            cancellationToken);
    }

    public async Task<JsonDocument> GetPageAsync(
        string pageId,
        CancellationToken cancellationToken)
    {
        ValidatePageId(pageId);
        return await confluence.GetAsync(
            $"wiki/rest/api/content/{Uri.EscapeDataString(pageId)}?expand=body.storage,version,space,history",
            cancellationToken);
    }

    public async Task<JsonDocument> CreatePageAsync(
        string spaceKey,
        string title,
        string storageHtml,
        string? parentPageId,
        CancellationToken cancellationToken)
    {
        ValidateSpaceKey(spaceKey);
        ValidateTitle(title);
        if (string.IsNullOrWhiteSpace(storageHtml))
        {
            throw new McpException("Page content must not be empty.");
        }

        var body = new Dictionary<string, object>
        {
            ["type"] = "page",
            ["title"] = title,
            ["space"] = new { key = spaceKey },
            ["body"] = new
            {
                storage = new
                {
                    value = storageHtml,
                    representation = "storage"
                }
            }
        };
        if (!string.IsNullOrWhiteSpace(parentPageId))
        {
            ValidatePageId(parentPageId);
            body["ancestors"] = new[] { new { id = parentPageId } };
        }

        return await confluence.PostAsync("wiki/rest/api/content", body, cancellationToken);
    }

    public async Task<JsonDocument> UpdatePageAsync(
        string pageId,
        string title,
        string storageHtml,
        CancellationToken cancellationToken)
    {
        ValidatePageId(pageId);
        ValidateTitle(title);
        if (string.IsNullOrWhiteSpace(storageHtml))
        {
            throw new McpException("Page content must not be empty.");
        }

        using var current = await confluence.GetAsync(
            $"wiki/rest/api/content/{Uri.EscapeDataString(pageId)}?expand=version",
            cancellationToken);
        var version = current.RootElement.GetProperty("version").GetProperty("number").GetInt32();

        var body = new
        {
            type = "page",
            title,
            version = new { number = version + 1 },
            body = new
            {
                storage = new
                {
                    value = storageHtml,
                    representation = "storage"
                }
            }
        };

        return await confluence.PutAsync(
            $"wiki/rest/api/content/{Uri.EscapeDataString(pageId)}",
            body,
            cancellationToken);
    }

    public async Task<JsonDocument> AddCommentAsync(
        string pageId,
        string comment,
        CancellationToken cancellationToken)
    {
        ValidatePageId(pageId);
        if (string.IsNullOrWhiteSpace(comment) || comment.Length > 32_767)
        {
            throw new McpException("Comment must contain 1 to 32,767 characters.");
        }

        var body = new
        {
            type = "comment",
            container = new { id = pageId, type = "page" },
            body = new
            {
                storage = new
                {
                    value = $"<p>{System.Net.WebUtility.HtmlEncode(comment)}</p>",
                    representation = "storage"
                }
            }
        };
        return await confluence.PostAsync("wiki/rest/api/content", body, cancellationToken);
    }

    private static void ValidatePageId(string pageId)
    {
        if (!Regex.IsMatch(pageId ?? string.Empty, @"^\d+$"))
        {
            throw new McpException("Confluence pageId must contain digits only.");
        }
    }

    private static void ValidateSpaceKey(string spaceKey)
    {
        if (string.IsNullOrWhiteSpace(spaceKey) || spaceKey.Length > 255)
        {
            throw new McpException("Provide a valid Confluence space key.");
        }
    }

    private static void ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 255)
        {
            throw new McpException("Title must contain 1 to 255 characters.");
        }
    }
}
