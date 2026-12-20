using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol;
using JiraGitHubMcp.ApiClients;

namespace JiraGitHubMcp.Services;

public sealed class GitHubWorkflowService(GitHubApiClient github)
{
    public async Task<JsonDocument> SearchIssuesAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length > 2000)
        {
            throw new McpException("Search query must contain 1 to 2,000 characters.");
        }
        if (maxResults is < 1 or > 100)
        {
            throw new McpException("maxResults must be between 1 and 100.");
        }

        var path = $"search/issues?q={Uri.EscapeDataString(query)}&per_page={maxResults}";
        return await github.GetAsync(path, cancellationToken);
    }

    public async Task<JsonDocument> GetIssueAsync(
        string owner,
        string repository,
        int issueNumber,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(issueNumber);
        return await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/issues/{issueNumber}",
            cancellationToken);
    }

    public async Task<JsonDocument> CreateIssueAsync(
        string owner,
        string repository,
        string title,
        string? body,
        string[]? labels,
        string[]? assignees,
        CancellationToken cancellationToken)
    {
        ValidateTitle(title);
        var path = $"{GitHubApiClient.RepositoryPath(owner, repository)}/issues";
        return await github.PostAsync(path, new
        {
            title,
            body,
            labels = labels ?? Array.Empty<string>(),
            assignees = assignees ?? Array.Empty<string>()
        }, cancellationToken);
    }

    public async Task<JsonDocument> UpdateIssueAsync(
        string owner,
        string repository,
        int issueNumber,
        string? title,
        string? body,
        string? state,
        string[]? labels,
        string[]? assignees,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(issueNumber);
        if (state is not null && state is not ("open" or "closed"))
        {
            throw new McpException("Issue state must be open or closed.");
        }
        if (title is not null)
        {
            ValidateTitle(title);
        }

        var fields = new Dictionary<string, object?>();
        if (title is not null) fields["title"] = title;
        if (body is not null) fields["body"] = body;
        if (state is not null) fields["state"] = state;
        if (labels is not null) fields["labels"] = labels;
        if (assignees is not null) fields["assignees"] = assignees;
        if (fields.Count == 0)
        {
            throw new McpException("Provide at least one issue field to update.");
        }

        return await github.PatchAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/issues/{issueNumber}",
            fields,
            cancellationToken);
    }

    public async Task<JsonDocument> AddIssueCommentAsync(
        string owner,
        string repository,
        int issueNumber,
        string comment,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(issueNumber);
        if (string.IsNullOrWhiteSpace(comment) || comment.Length > 65_536)
        {
            throw new McpException("Comment must contain 1 to 65,536 characters.");
        }
        return await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/issues/{issueNumber}/comments",
            new { body = comment },
            cancellationToken);
    }

    public async Task<JsonDocument> ListPullRequestsAsync(
        string owner,
        string repository,
        string state,
        string? head,
        string? baseBranch,
        int maxResults,
        CancellationToken cancellationToken)
    {
        if (state is not ("open" or "closed" or "all"))
        {
            throw new McpException("Pull request state must be open, closed, or all.");
        }
        if (maxResults is < 1 or > 100)
        {
            throw new McpException("maxResults must be between 1 and 100.");
        }

        var query = new List<string>
        {
            $"state={Uri.EscapeDataString(state)}",
            $"per_page={maxResults}"
        };
        if (!string.IsNullOrWhiteSpace(head)) query.Add($"head={Uri.EscapeDataString(head)}");
        if (!string.IsNullOrWhiteSpace(baseBranch)) query.Add($"base={Uri.EscapeDataString(baseBranch)}");

        return await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls?{string.Join("&", query)}",
            cancellationToken);
    }

    public async Task<JsonDocument> GetPullRequestAsync(
        string owner,
        string repository,
        int pullNumber,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        return await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}",
            cancellationToken);
    }

    public async Task<JsonDocument> GetPullRequestStatusAsync(
        string owner,
        string repository,
        int pullNumber,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        var repositoryPath = GitHubApiClient.RepositoryPath(owner, repository);
        using var pull = await github.GetAsync($"{repositoryPath}/pulls/{pullNumber}", cancellationToken);
        var sha = pull.RootElement.GetProperty("head").GetProperty("sha").GetString();
        if (string.IsNullOrWhiteSpace(sha))
        {
            throw new McpException($"GitHub did not return a head commit SHA for pull request {pullNumber}.");
        }

        using var commitStatus = await github.GetAsync(
            $"{repositoryPath}/commits/{Uri.EscapeDataString(sha)}/status",
            cancellationToken);
        using var checkRuns = await github.GetAsync(
            $"{repositoryPath}/commits/{Uri.EscapeDataString(sha)}/check-runs?filter=latest",
            cancellationToken);

        return JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            commitStatus = commitStatus.RootElement,
            checkRuns = checkRuns.RootElement
        }));
    }

    public async Task<JsonDocument> ListPullRequestFilesAsync(
        string owner,
        string repository,
        int pullNumber,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        return await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/files?per_page=100",
            cancellationToken);
    }

    public async Task<JsonDocument> AddPullRequestCommentAsync(
        string owner,
        string repository,
        int pullNumber,
        string comment,
        CancellationToken cancellationToken) =>
        await AddIssueCommentAsync(owner, repository, pullNumber, comment, cancellationToken);

    public async Task<JsonDocument> UpdatePullRequestAsync(
        string owner,
        string repository,
        int pullNumber,
        string? title,
        string? body,
        string? state,
        string? baseBranch,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        if (state is not null && state is not ("open" or "closed"))
        {
            throw new McpException("Pull request state must be open or closed.");
        }
        if (title is not null) ValidateTitle(title);

        var fields = new Dictionary<string, object>();
        if (title is not null) fields["title"] = title;
        if (body is not null) fields["body"] = body;
        if (state is not null) fields["state"] = state;
        if (baseBranch is not null) fields["base"] = baseBranch;
        if (fields.Count == 0)
        {
            throw new McpException("Provide at least one pull request field to update.");
        }

        return await github.PatchAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}",
            fields,
            cancellationToken);
    }

    public async Task<JsonDocument> RequestReviewersAsync(
        string owner,
        string repository,
        int pullNumber,
        string[] reviewers,
        string[]? teamReviewers,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        if (reviewers.Length == 0 && (teamReviewers is null || teamReviewers.Length == 0))
        {
            throw new McpException("Provide at least one user or team reviewer.");
        }
        return await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/requested_reviewers",
            new
            {
                reviewers,
                team_reviewers = teamReviewers ?? Array.Empty<string>()
            },
            cancellationToken);
    }

    public async Task<JsonDocument> CreatePullRequestAsync(
        string owner,
        string repository,
        string head,
        string baseBranch,
        string title,
        string body,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(head) ||
            string.IsNullOrWhiteSpace(baseBranch) ||
            string.IsNullOrWhiteSpace(title) ||
            title.Length > 256)
        {
            throw new McpException("Provide source and target branches and a non-empty title of at most 256 characters.");
        }

        return await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls",
            new { title, head, @base = baseBranch, body },
            cancellationToken);
    }

    public async Task<JsonDocument> GetPullRequestReviewCommentsAsync(
        string owner,
        string repository,
        int pullNumber,
        int page,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        if (page is < 1 or > 100)
        {
            throw new McpException("Page must be between 1 and 100.");
        }

        return await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/comments?per_page=100&page={page}",
            cancellationToken);
    }

    public async Task<JsonDocument> RequestCopilotReviewAsync(
        string owner,
        string repository,
        int pullNumber,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        return await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/copilot-code-review",
            new { },
            cancellationToken);
    }

    public async Task<JsonDocument> MergePullRequestAsync(
        string owner,
        string repository,
        int pullNumber,
        string mergeMethod,
        string confirmationPhrase,
        CancellationToken cancellationToken)
    {
        ValidateIssueNumber(pullNumber);
        if (!string.Equals(Environment.GetEnvironmentVariable("GITHUB_ALLOW_MERGE"), "true", StringComparison.OrdinalIgnoreCase))
        {
            throw new McpException("Merging is disabled. Set GITHUB_ALLOW_MERGE=true only if you intend to enable merging.");
        }

        var expected = $"MERGE {owner}/{repository}#{pullNumber}";
        if (!string.Equals(confirmationPhrase, expected, StringComparison.Ordinal))
        {
            throw new McpException($"Merge not performed. After explicit approval, provide exactly: {expected}");
        }
        if (mergeMethod is not ("merge" or "squash" or "rebase"))
        {
            throw new McpException("Merge method must be merge, squash, or rebase.");
        }

        return await github.PutAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/merge",
            new { merge_method = mergeMethod },
            cancellationToken);
    }

    private static void ValidateIssueNumber(int issueNumber)
    {
        if (issueNumber < 1)
        {
            throw new McpException("Issue or pull request number must be positive.");
        }
    }

    private static void ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 256)
        {
            throw new McpException("Title must contain 1 to 256 characters.");
        }
    }
}
