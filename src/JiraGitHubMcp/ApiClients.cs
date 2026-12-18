using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol;

namespace JiraGitHubMcp;

public sealed class GitHubApiClient
{
    private const string ApiVersion = "2026-03-10";
    private readonly HttpClient _httpClient;

    public GitHubApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("https://api.github.com/");
    }

    public async Task<JsonDocument> GetAsync(string path, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Get, path, null, cancellationToken);

    public async Task<JsonDocument> PostAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Post, path, body, cancellationToken);

    public async Task<JsonDocument> PutAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Put, path, body, cancellationToken);

    public async Task<JsonDocument> PatchAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Patch, path, body, cancellationToken);

    public async Task<JsonDocument> DeleteAsync(string path, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Delete, path, null, cancellationToken);

    public static string RepositoryPath(string owner, string repository)
    {
        ValidatePathSegment(owner, nameof(owner));
        ValidatePathSegment(repository, nameof(repository));
        return $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}";
    }

    private async Task<JsonDocument> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new McpException("Set the GITHUB_TOKEN environment variable to use GitHub tools.");
        }

        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", ApiVersion);
        request.Headers.UserAgent.ParseAdd("JiraGitHubWorkflowMcp/1.0");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new McpException(
                $"GitHub API returned HTTP {(int)response.StatusCode} ({response.StatusCode}): {Limit(responseBody)}");
        }

        return string.IsNullOrWhiteSpace(responseBody)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(responseBody);
    }

    private static void ValidatePathSegment(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value is "." or ".." ||
            !Regex.IsMatch(value, @"^[A-Za-z0-9_.-]+$"))
        {
            throw new McpException($"{parameterName} must contain only letters, numbers, '.', '_' or '-'.");
        }
    }

    internal static string Limit(string value) => value.Length <= 2000 ? value : value[..2000] + "...";
}

public sealed class JiraApiClient(HttpClient httpClient)
{
    public async Task<JsonDocument> SearchIssuesAsync(
        string jql,
        int maxResults,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jql) || jql.Length > 2000)
        {
            throw new McpException("JQL must contain 1 to 2,000 characters.");
        }
        if (maxResults < 1 || maxResults > 100)
        {
            throw new McpException("maxResults must be between 1 and 100.");
        }

        return await SendAsync(
            HttpMethod.Post,
            "rest/api/3/search/jql",
            new
            {
                jql,
                maxResults,
                fields = new[] { "summary", "status", "assignee", "issuetype", "priority", "updated" }
            },
            cancellationToken);
    }

    public Task<JsonDocument> GetProjectsAsync(CancellationToken cancellationToken) =>
        SendAsync(
            HttpMethod.Get,
            "rest/api/3/project/search?startAt=0&maxResults=50",
            null,
            cancellationToken);

    public async Task<JsonDocument> GetProjectIssueTypesAsync(
        string projectKey,
        CancellationToken cancellationToken)
    {
        ValidateProjectKey(projectKey);
        return await SendAsync(
            HttpMethod.Get,
            $"rest/api/3/issue/createmeta/{Uri.EscapeDataString(projectKey)}/issuetypes",
            null,
            cancellationToken);
    }

    public Task<JsonDocument> GetPrioritiesAsync(CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, "rest/api/3/priority", null, cancellationToken);

    public async Task<JsonDocument> GetIssueAsync(string issueKey, CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        return await SendAsync(
            HttpMethod.Get,
            $"rest/api/3/issue/{Uri.EscapeDataString(issueKey)}?fields=summary,status,description,assignee,reporter,issuetype,priority,labels,duedate,project",
            null,
            cancellationToken);
    }

    public async Task<JsonDocument> UpdateIssueAsync(
        string issueKey,
        object fields,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        return await SendAsync(
            HttpMethod.Put,
            $"rest/api/3/issue/{Uri.EscapeDataString(issueKey)}",
            new { fields },
            cancellationToken);
    }

    public async Task<JsonDocument> UpdateLabelsAsync(
        string issueKey,
        string[] labels,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        if (labels is null ||
            labels.Length > 50 ||
            labels.Any(label => string.IsNullOrWhiteSpace(label) || label.Length > 255))
        {
            throw new McpException("Provide at most 50 non-empty labels, each no longer than 255 characters.");
        }

        return await UpdateIssueAsync(issueKey, new { labels }, cancellationToken);
    }

    public async Task<JsonDocument> UpdatePriorityAsync(
        string issueKey,
        string priority,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        if (string.IsNullOrWhiteSpace(priority))
        {
            throw new McpException("Provide a priority name or id.");
        }

        object priorityValue = long.TryParse(priority, NumberStyles.None, CultureInfo.InvariantCulture, out _)
            ? new { id = priority }
            : new { name = priority };
        return await UpdateIssueAsync(issueKey, new { priority = priorityValue }, cancellationToken);
    }

    public async Task<JsonDocument> UpdateDueDateAsync(
        string issueKey,
        string? dueDate,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        if (!string.IsNullOrWhiteSpace(dueDate) &&
            !DateOnly.TryParseExact(dueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            throw new McpException("Due date must use YYYY-MM-DD, or be empty to clear it.");
        }

        return await UpdateIssueAsync(issueKey, new { duedate = string.IsNullOrWhiteSpace(dueDate) ? null : dueDate }, cancellationToken);
    }

    public async Task<JsonDocument> GetTransitionsAsync(
        string issueKey,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        return await SendAsync(
            HttpMethod.Get,
            $"rest/api/3/issue/{Uri.EscapeDataString(issueKey)}/transitions",
            null,
            cancellationToken);
    }

    public async Task<JsonDocument> TransitionIssueAsync(
        string issueKey,
        string transition,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        if (string.IsNullOrWhiteSpace(transition))
        {
            throw new McpException("Provide a transition id or name.");
        }

        using var transitions = await GetTransitionsAsync(issueKey, cancellationToken);
        var matches = transitions.RootElement
            .GetProperty("transitions")
            .EnumerateArray()
            .Where(item =>
                item.GetProperty("id").GetString() == transition ||
                string.Equals(item.GetProperty("name").GetString(), transition, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (matches.Length == 0)
        {
            var available = string.Join(", ",
                transitions.RootElement.GetProperty("transitions").EnumerateArray()
                    .Select(item =>
                        item.GetProperty("name").GetString() + " (" +
                        item.GetProperty("id").GetString() + ")"));
            throw new McpException(
                $"Transition '{transition}' is not available for {issueKey}. Available transitions: {available}");
        }

        var transitionId = matches[0].GetProperty("id").GetString();
        return await SendAsync(
            HttpMethod.Post,
            $"rest/api/3/issue/{Uri.EscapeDataString(issueKey)}/transitions",
            new { transition = new { id = transitionId } },
            cancellationToken);
    }

    public async Task<JsonDocument> CreateIssueAsync(
        string projectKey,
        string summary,
        string issueType,
        string? description,
        string? assigneeAccountId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(projectKey) ||
            !Regex.IsMatch(projectKey, @"^[A-Za-z][A-Za-z0-9_]*$"))
        {
            throw new McpException("Provide a valid Jira project key.");
        }
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 255)
        {
            throw new McpException("The summary must contain 1 to 255 characters.");
        }
        if (string.IsNullOrWhiteSpace(issueType))
        {
            throw new McpException("Provide a Jira issue type, such as Story or Task.");
        }

        var fields = new Dictionary<string, object>
        {
            ["project"] = new { key = projectKey },
            ["summary"] = summary,
            ["issuetype"] = new { name = issueType }
        };

        if (!string.IsNullOrWhiteSpace(description))
        {
            fields["description"] = CreateAdfDocument(description);
        }
        if (!string.IsNullOrWhiteSpace(assigneeAccountId))
        {
            fields["assignee"] = new { accountId = assigneeAccountId };
        }

        return await SendAsync(
            HttpMethod.Post,
            "rest/api/3/issue",
            new { fields },
            cancellationToken);
    }

    public async Task<JsonDocument> AddCommentAsync(
        string issueKey,
        string comment,
        CancellationToken cancellationToken)
    {
        ValidateIssueKey(issueKey);
        if (string.IsNullOrWhiteSpace(comment) || comment.Length > 10_000)
        {
            throw new McpException("The comment must contain 1 to 10,000 characters.");
        }

        var body = new
        {
            body = new
            {
                type = "doc",
                version = 1,
                content = new[]
                {
                    new
                    {
                        type = "paragraph",
                        content = new[] { new { type = "text", text = comment } }
                    }
                }
            }
        };

        return await SendAsync(
            HttpMethod.Post,
            $"rest/api/3/issue/{Uri.EscapeDataString(issueKey)}/comment",
            body,
            cancellationToken);
    }

    public static object CreateAdfDocument(string text)
    {
        var paragraphs = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Select(line => new
            {
                type = "paragraph",
                content = string.IsNullOrEmpty(line)
                    ? Array.Empty<object>()
                    : new object[] { new { type = "text", text = line } }
            })
            .ToArray();

        return new
        {
            type = "doc",
            version = 1,
            content = paragraphs
        };
    }

    private async Task<JsonDocument> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        var baseUrl = Environment.GetEnvironmentVariable("JIRA_BASE_URL");
        var email = Environment.GetEnvironmentVariable("JIRA_EMAIL");
        var token = Environment.GetEnvironmentVariable("JIRA_API_TOKEN");

        if (string.IsNullOrWhiteSpace(baseUrl) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            throw new McpException(
                "Set JIRA_BASE_URL, JIRA_EMAIL, and JIRA_API_TOKEN to use Jira tools.");
        }
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment))
        {
            throw new McpException("JIRA_BASE_URL must be an HTTPS site URL without credentials, query, or fragment.");
        }

        var requestUri = new Uri(baseUri.ToString().TrimEnd('/') + "/" + path, UriKind.Absolute);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{email}:{token}"));
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new McpException(
                $"Jira API returned HTTP {(int)response.StatusCode} ({response.StatusCode}): {GitHubApiClient.Limit(responseBody)}");
        }

        return JsonDocument.Parse(responseBody);
    }

    private static void ValidateIssueKey(string issueKey)
    {
        if (string.IsNullOrWhiteSpace(issueKey) ||
            !Regex.IsMatch(issueKey, @"^[A-Za-z][A-Za-z0-9_]*-\d+$"))
        {
            throw new McpException("Provide a Jira issue key such as PROJ-123.");
        }
    }

    private static void ValidateProjectKey(string projectKey)
    {
        if (string.IsNullOrWhiteSpace(projectKey) ||
            !Regex.IsMatch(projectKey, @"^[A-Za-z][A-Za-z0-9_]*$"))
        {
            throw new McpException("Provide a valid Jira project key.");
        }
    }
}
