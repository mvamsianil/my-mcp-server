using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Services;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class GitHubWorkflowTools
{
    [McpServerTool(Name = "github_search_issues", ReadOnly = true)]
    [Description("Searches GitHub issues and pull requests using GitHub search syntax.")]
    public static async Task<string> SearchIssues(
        GitHubApiClient github,
        [Description("GitHub search query, for example is:issue is:open repo:owner/repository.")] string query,
        CancellationToken cancellationToken,
        [Description("Maximum number of results from 1 to 100.")] int maxResults = 25)
    {
        using var result = await new GitHubWorkflowService(github).SearchIssuesAsync(query, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_issue", ReadOnly = true)]
    [Description("Gets a GitHub issue by repository and issue number.")]
    public static async Task<string> GetIssue(GitHubApiClient github, string owner, string repository, int issueNumber, CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).GetIssueAsync(owner, repository, issueNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_create_issue", Destructive = true)]
    [Description("Creates a GitHub issue. Use only when the user requests creation.")]
    public static async Task<string> CreateIssue(
        GitHubApiClient github,
        string owner,
        string repository,
        string title,
        string? body,
        [Description("Labels to apply.")] string[]? labels,
        [Description("GitHub usernames to assign.")] string[]? assignees,
        CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).CreateIssueAsync(owner, repository, title, body, labels, assignees, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_update_issue", Destructive = true)]
    [Description("Updates a GitHub issue title, body, state, labels, or assignees.")]
    public static async Task<string> UpdateIssue(
        GitHubApiClient github,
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
        using var result = await new GitHubWorkflowService(github).UpdateIssueAsync(owner, repository, issueNumber, title, body, state, labels, assignees, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_add_issue_comment", Destructive = true)]
    [Description("Adds a comment to a GitHub issue or pull request.")]
    public static async Task<string> AddIssueComment(GitHubApiClient github, string owner, string repository, int issueNumber, string comment, CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).AddIssueCommentAsync(owner, repository, issueNumber, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_list_pull_requests", ReadOnly = true)]
    [Description("Lists pull requests in a GitHub repository.")]
    public static async Task<string> ListPullRequests(
        GitHubApiClient github,
        string owner,
        string repository,
        [Description("open, closed, or all.")] string state,
        string? head,
        string? baseBranch,
        CancellationToken cancellationToken,
        int maxResults = 25)
    {
        using var result = await new GitHubWorkflowService(github).ListPullRequestsAsync(owner, repository, state, head, baseBranch, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request", ReadOnly = true)]
    [Description("Gets details for a GitHub pull request.")]
    public static async Task<string> GetPullRequest(GitHubApiClient github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).GetPullRequestAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request_status", ReadOnly = true)]
    [Description("Gets combined commit status and checks for a pull request.")]
    public static async Task<string> GetPullRequestStatus(GitHubApiClient github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).GetPullRequestStatusAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_list_pull_request_files", ReadOnly = true)]
    [Description("Lists files changed in a GitHub pull request.")]
    public static async Task<string> ListPullRequestFiles(GitHubApiClient github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).ListPullRequestFilesAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_update_pull_request", Destructive = true)]
    [Description("Updates a pull request title, body, state, or base branch.")]
    public static async Task<string> UpdatePullRequest(
        GitHubApiClient github,
        string owner,
        string repository,
        int pullNumber,
        string? title,
        string? body,
        string? state,
        string? baseBranch,
        CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).UpdatePullRequestAsync(owner, repository, pullNumber, title, body, state, baseBranch, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_request_reviewers", Destructive = true)]
    [Description("Requests user and team reviewers for a pull request.")]
    public static async Task<string> RequestReviewers(
        GitHubApiClient github,
        string owner,
        string repository,
        int pullNumber,
        string[] reviewers,
        string[]? teamReviewers,
        CancellationToken cancellationToken)
    {
        using var result = await new GitHubWorkflowService(github).RequestReviewersAsync(owner, repository, pullNumber, reviewers, teamReviewers, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_create_pull_request", Destructive = true)]
    [Description("Creates a GitHub pull request from an already-pushed branch.")]
    public static async Task<string> CreatePullRequest(GitHubApiClient github, string owner, string repository, string head, string baseBranch, string title, string body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(head) || string.IsNullOrWhiteSpace(baseBranch) || string.IsNullOrWhiteSpace(title) || title.Length > 256)
            throw new McpException("Provide source and target branches and a non-empty title of at most 256 characters.");
        using var result = await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls",
            new { title, head, @base = baseBranch, body },
            cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request_review_comments", ReadOnly = true)]
    [Description("Lists review comments on a GitHub pull request.")]
    public static async Task<string> GetPullRequestReviewComments(GitHubApiClient github, string owner, string repository, int pullNumber, CancellationToken cancellationToken, int page = 1)
    {
        if (pullNumber < 1) throw new McpException("Pull request number must be positive.");
        if (page is < 1 or > 100) throw new McpException("Page must be between 1 and 100.");
        using var result = await github.GetAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/comments?per_page=100&page={page}",
            cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_request_copilot_review")]
    [Description("Requests a GitHub Copilot code review for a pull request.")]
    public static async Task<string> RequestCopilotReview(GitHubApiClient github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        if (pullNumber < 1) throw new McpException("Pull request number must be positive.");
        using var result = await github.PostAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/copilot-code-review",
            new { },
            cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_merge_pull_request", Destructive = true)]
    [Description("Merges a pull request only when explicitly enabled and confirmation is exact.")]
    public static async Task<string> MergePullRequest(GitHubApiClient github, string owner, string repository, int pullNumber, string mergeMethod, string confirmationPhrase, CancellationToken cancellationToken)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("GITHUB_ALLOW_MERGE"), "true", StringComparison.OrdinalIgnoreCase))
            throw new McpException("Merging is disabled. Set GITHUB_ALLOW_MERGE=true only if you intend to enable merging.");
        var expected = $"MERGE {owner}/{repository}#{pullNumber}";
        if (!string.Equals(confirmationPhrase, expected, StringComparison.Ordinal))
            throw new McpException($"Merge not performed. After explicit approval, provide exactly: {expected}");
        if (mergeMethod is not ("merge" or "squash" or "rebase"))
            throw new McpException("Merge method must be merge, squash, or rebase.");
        using var result = await github.PutAsync(
            $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/merge",
            new { merge_method = mergeMethod },
            cancellationToken);
        return result.RootElement.GetRawText();
    }
}
