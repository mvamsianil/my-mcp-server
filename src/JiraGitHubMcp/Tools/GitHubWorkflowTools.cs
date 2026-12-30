using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using JiraGitHubMcp.Services;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class GitHubWorkflowTools
{
    [McpServerTool(Name = "github_search_issues", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Searches GitHub issues and pull requests using GitHub search syntax.")]
    public static async Task<string> SearchIssues(
        GitHubWorkflowService github,
        [Description("GitHub search query, for example is:issue is:open repo:owner/repository.")] string query,
        CancellationToken cancellationToken,
        [Description("Maximum number of results from 1 to 100.")] int maxResults = 25)
    {
        using var result = await github.SearchIssuesAsync(query, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_issue", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Gets a GitHub issue by repository and issue number.")]
    public static async Task<string> GetIssue(GitHubWorkflowService github, string owner, string repository, int issueNumber, CancellationToken cancellationToken)
    {
        using var result = await github.GetIssueAsync(owner, repository, issueNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_create_issue", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Creates a GitHub issue. Use only when the user requests creation.")]
    public static async Task<string> CreateIssue(
        GitHubWorkflowService github,
        string owner,
        string repository,
        string title,
        string? body,
        [Description("Labels to apply.")] string[]? labels,
        [Description("GitHub usernames to assign.")] string[]? assignees,
        CancellationToken cancellationToken)
    {
        using var result = await github.CreateIssueAsync(owner, repository, title, body, labels, assignees, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_update_issue", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true)]
    [Description("Updates a GitHub issue title, body, state, labels, or assignees.")]
    public static async Task<string> UpdateIssue(
        GitHubWorkflowService github,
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
        using var result = await github.UpdateIssueAsync(owner, repository, issueNumber, title, body, state, labels, assignees, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_add_issue_comment", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Adds a comment to a GitHub issue or pull request.")]
    public static async Task<string> AddIssueComment(GitHubWorkflowService github, string owner, string repository, int issueNumber, string comment, CancellationToken cancellationToken)
    {
        using var result = await github.AddIssueCommentAsync(owner, repository, issueNumber, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_list_pull_requests", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Lists pull requests in a GitHub repository.")]
    public static async Task<string> ListPullRequests(
        GitHubWorkflowService github,
        string owner,
        string repository,
        [Description("open, closed, or all.")] string state,
        string? head,
        string? baseBranch,
        CancellationToken cancellationToken,
        int maxResults = 25)
    {
        using var result = await github.ListPullRequestsAsync(owner, repository, state, head, baseBranch, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Gets details for a GitHub pull request.")]
    public static async Task<string> GetPullRequest(GitHubWorkflowService github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await github.GetPullRequestAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request_status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Gets both the combined commit status and check runs for a pull request's head commit.")]
    public static async Task<string> GetPullRequestStatus(GitHubWorkflowService github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await github.GetPullRequestStatusAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_list_pull_request_files", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Lists files changed in a GitHub pull request.")]
    public static async Task<string> ListPullRequestFiles(GitHubWorkflowService github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await github.ListPullRequestFilesAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_update_pull_request", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true)]
    [Description("Updates a pull request title, body, state, or base branch.")]
    public static async Task<string> UpdatePullRequest(
        GitHubWorkflowService github,
        string owner,
        string repository,
        int pullNumber,
        string? title,
        string? body,
        string? state,
        string? baseBranch,
        CancellationToken cancellationToken)
    {
        using var result = await github.UpdatePullRequestAsync(owner, repository, pullNumber, title, body, state, baseBranch, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_request_reviewers", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Requests user and team reviewers for a pull request.")]
    public static async Task<string> RequestReviewers(
        GitHubWorkflowService github,
        string owner,
        string repository,
        int pullNumber,
        string[] reviewers,
        string[]? teamReviewers,
        CancellationToken cancellationToken)
    {
        using var result = await github.RequestReviewersAsync(owner, repository, pullNumber, reviewers, teamReviewers, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_create_pull_request", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Creates a GitHub pull request from an already-pushed branch.")]
    public static async Task<string> CreatePullRequest(GitHubWorkflowService github, string owner, string repository, string head, string baseBranch, string title, string body, CancellationToken cancellationToken)
    {
        using var result = await github.CreatePullRequestAsync(
            owner, repository, head, baseBranch, title, body, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request_review_comments", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Lists review comments on a GitHub pull request.")]
    public static async Task<string> GetPullRequestReviewComments(GitHubWorkflowService github, string owner, string repository, int pullNumber, CancellationToken cancellationToken, int page = 1)
    {
        using var result = await github.GetPullRequestReviewCommentsAsync(owner, repository, pullNumber, page, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_request_copilot_review", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description("Requests a GitHub Copilot code review for a pull request.")]
    public static async Task<string> RequestCopilotReview(GitHubWorkflowService github, string owner, string repository, int pullNumber, CancellationToken cancellationToken)
    {
        using var result = await github.RequestCopilotReviewAsync(owner, repository, pullNumber, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_merge_pull_request", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Merges a pull request only when explicitly enabled and confirmation is exact.")]
    public static async Task<string> MergePullRequest(GitHubWorkflowService github, string owner, string repository, int pullNumber, string mergeMethod, string confirmationPhrase, CancellationToken cancellationToken)
    {
        using var result = await github.MergePullRequestAsync(
            owner, repository, pullNumber, mergeMethod, confirmationPhrase, cancellationToken);
        return result.RootElement.GetRawText();
    }
}
