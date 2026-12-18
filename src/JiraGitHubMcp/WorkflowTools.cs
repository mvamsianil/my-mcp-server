using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp;

[McpServerToolType]
public static class WorkflowTools
{
    [McpServerTool(Name = "jira_search_issues", ReadOnly = true), Description("Searches Jira issues using JQL and returns a bounded set of common issue fields.")]
    public static async Task<string> JiraSearchIssues(
        JiraApiClient jira,
        [Description("Jira Query Language expression, for example project = ENG AND status = \"In Progress\" ORDER BY updated DESC.")] string jql,
        CancellationToken cancellationToken,
        [Description("Maximum number of issues to return, from 1 to 100.")] int maxResults = 25)
    {
        using var result = await jira.SearchIssuesAsync(jql, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_list_projects", ReadOnly = true), Description("Lists Jira projects visible to the authenticated user.")]
    public static async Task<string> JiraListProjects(
        JiraApiClient jira,
        CancellationToken cancellationToken)
    {
        using var result = await jira.GetProjectsAsync(cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_get_project_issue_types", ReadOnly = true), Description("Lists issue types available for creating issues in a Jira project.")]
    public static async Task<string> JiraGetProjectIssueTypes(
        JiraApiClient jira,
        [Description("Jira project key, for example ENG.")] string projectKey,
        CancellationToken cancellationToken)
    {
        using var result = await jira.GetProjectIssueTypesAsync(projectKey, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_list_priorities", ReadOnly = true), Description("Lists Jira priorities available to the authenticated user.")]
    public static async Task<string> JiraListPriorities(
        JiraApiClient jira,
        CancellationToken cancellationToken)
    {
        using var result = await jira.GetPrioritiesAsync(cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_get_issue", ReadOnly = true), Description("Reads a Jira Cloud issue's summary, status, description, assignee, and reporter.")]
    public static async Task<string> JiraGetIssue(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        CancellationToken cancellationToken)
    {
        using var issue = await jira.GetIssueAsync(issueKey, cancellationToken);
        return issue.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_summary", Destructive = true), Description("Updates the Jira issue summary/header. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateSummary(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("New Jira issue summary/header.")] string summary,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 255)
        {
            throw new McpException("The summary must contain 1 to 255 characters.");
        }

        using var result = await jira.UpdateIssueAsync(issueKey, new { summary }, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_header", Destructive = true), Description("Alias for jira_update_summary that updates the Jira issue header.")]
    public static Task<string> JiraUpdateHeader(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("New Jira issue header.")] string header,
        CancellationToken cancellationToken)
    {
        return JiraUpdateSummary(jira, issueKey, header, cancellationToken);
    }

    [McpServerTool(Name = "jira_update_description", Destructive = true), Description("Updates the Jira issue description. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateDescription(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("New Jira issue description in plain text.")] string description,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 32767)
        {
            throw new McpException("The description must contain 1 to 32,767 characters.");
        }

        var fields = new { description = JiraApiClient.CreateAdfDocument(description) };
        using var result = await jira.UpdateIssueAsync(issueKey, fields, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_labels", Destructive = true), Description("Replaces the labels on a Jira issue. Pass an empty array to remove all labels.")]
    public static async Task<string> JiraUpdateLabels(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("The complete replacement list of labels, or an empty list to clear labels.")] string[] labels,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateLabelsAsync(issueKey, labels, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_priority", Destructive = true), Description("Updates a Jira issue priority using its name or id.")]
    public static async Task<string> JiraUpdatePriority(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Priority name or id, such as High or 2.")] string priority,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdatePriorityAsync(issueKey, priority, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_due_date", Destructive = true), Description("Sets or clears a Jira issue due date. Use YYYY-MM-DD or an empty string to clear.")]
    public static async Task<string> JiraUpdateDueDate(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Due date in YYYY-MM-DD format, or an empty string to clear it.")] string? dueDate,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateDueDateAsync(issueKey, dueDate, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_assignee", Destructive = true), Description("Updates or unassigns a Jira issue assignee. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateAssignee(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Jira account ID for the assignee, or an empty string to unassign.")] string? accountId,
        CancellationToken cancellationToken)
    {
        object assignee = string.IsNullOrWhiteSpace(accountId)
            ? null!
            : new { accountId };
        using var result = await jira.UpdateIssueAsync(issueKey, new { assignee }, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_get_transitions", ReadOnly = true), Description("Lists the status transitions available for a Jira issue.")]
    public static async Task<string> JiraGetTransitions(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        CancellationToken cancellationToken)
    {
        using var result = await jira.GetTransitionsAsync(issueKey, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_status", Destructive = true), Description("Changes a Jira issue status through an available workflow transition. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateStatus(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Available Jira transition id or exact transition name, for example Done or In Progress.")] string transition,
        CancellationToken cancellationToken)
    {
        using var result = await jira.TransitionIssueAsync(issueKey, transition, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_transition_issue", Destructive = true), Description("Alias for jira_update_status that applies a Jira workflow transition.")]
    public static Task<string> JiraTransitionIssue(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Available Jira transition id or exact transition name.")] string transition,
        CancellationToken cancellationToken)
    {
        return JiraUpdateStatus(jira, issueKey, transition, cancellationToken);
    }

    [McpServerTool(Name = "jira_create_issue", Destructive = true), Description("Creates a Jira Cloud issue. Use only when the user requests creation.")]
    public static async Task<string> JiraCreateIssue(
        JiraApiClient jira,
        [Description("Jira project key, for example ENG.")] string projectKey,
        [Description("Issue summary/header.")] string summary,
        [Description("Jira issue type, for example Story or Task.")] string issueType,
        [Description("Optional plain-text description.")] string? description,
        [Description("Optional Jira account ID for the assignee.")] string? assigneeAccountId,
        CancellationToken cancellationToken)
    {
        using var result = await jira.CreateIssueAsync(
            projectKey,
            summary,
            issueType,
            description,
            assigneeAccountId,
            cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_add_comment", Destructive = true), Description("Adds a comment to a Jira Cloud issue. Use only when the user requests posting the update.")]
    public static async Task<string> JiraAddComment(
        JiraApiClient jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        [Description("Comment text to post to the issue.")] string comment,
        CancellationToken cancellationToken)
    {
        using var result = await jira.AddCommentAsync(issueKey, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_create_pull_request", Destructive = true), Description("Creates a GitHub pull request from an already-pushed branch. Copilot or the user must make, commit, and push code changes separately.")]
    public static async Task<string> GitHubCreatePullRequest(
        GitHubApiClient github,
        [Description("GitHub repository owner or organization.")] string owner,
        [Description("Repository name.")] string repository,
        [Description("Pushed source branch name.")] string head,
        [Description("Target branch name.")] string baseBranch,
        [Description("Pull request title.")] string title,
        [Description("Pull request description, including the Jira issue key when applicable.")] string body,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(head) || string.IsNullOrWhiteSpace(baseBranch) ||
            string.IsNullOrWhiteSpace(title) || title.Length > 256)
        {
            throw new McpException("Provide source and target branches and a non-empty title of at most 256 characters.");
        }

        var path = $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls";
        using var result = await github.PostAsync(path, new { title, head, @base = baseBranch, body }, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_get_pull_request_review_comments", ReadOnly = true), Description("Lists review comments on a GitHub pull request, including Copilot review comments and severity when available.")]
    public static async Task<string> GitHubGetPullRequestReviewComments(
        GitHubApiClient github,
        [Description("GitHub repository owner or organization.")] string owner,
        [Description("Repository name.")] string repository,
        [Description("Pull request number.")] int pullNumber,
        CancellationToken cancellationToken,
        [Description("Page number, starting at 1 (100 comments per page).")] int page = 1)
    {
        ValidatePullNumber(pullNumber);
        if (page < 1 || page > 100)
        {
            throw new McpException("Page must be between 1 and 100.");
        }

        var path = $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/comments?per_page=100&page={page}";
        using var result = await github.GetAsync(path, cancellationToken);
        var comments = result.RootElement.EnumerateArray().Select(comment => new
        {
            id = comment.GetProperty("id").GetInt64(),
            author = comment.TryGetProperty("user", out var user) &&
                     user.ValueKind == JsonValueKind.Object &&
                     user.TryGetProperty("login", out var login)
                ? login.GetString()
                : null,
            path = comment.TryGetProperty("path", out var filePath) ? filePath.GetString() : null,
            line = comment.TryGetProperty("line", out var line) && line.ValueKind == JsonValueKind.Number
                ? line.GetInt32()
                : (int?)null,
            body = comment.TryGetProperty("body", out var bodyValue)
                ? GitHubApiClient.Limit(bodyValue.GetString() ?? string.Empty)
                : string.Empty,
            isCopilotReview = comment.TryGetProperty("is_copilot_code_review", out var isCopilot) &&
                              isCopilot.ValueKind == JsonValueKind.True,
            severity = comment.TryGetProperty("copilot_code_review_severity", out var severityValue)
                ? severityValue.GetString()
                : null,
            url = comment.TryGetProperty("html_url", out var htmlUrl) ? htmlUrl.GetString() : null
        });

        return JsonSerializer.Serialize(comments);
    }

    [McpServerTool(Name = "github_request_copilot_review"), Description("Requests a GitHub Copilot code review for a pull request. Requires repository and account eligibility.")]
    public static async Task<string> GitHubRequestCopilotReview(
        GitHubApiClient github,
        [Description("GitHub repository owner or organization.")] string owner,
        [Description("Repository name.")] string repository,
        [Description("Pull request number.")] int pullNumber,
        CancellationToken cancellationToken)
    {
        ValidatePullNumber(pullNumber);
        var path = $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/copilot-code-review";
        using var result = await github.PostAsync(path, new { }, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "github_merge_pull_request", Destructive = true), Description("Merges an open GitHub pull request only when GITHUB_ALLOW_MERGE=true and the user has explicitly confirmed by providing the exact confirmation phrase MERGE owner/repository#number.")]
    public static async Task<string> GitHubMergePullRequest(
        GitHubApiClient github,
        [Description("GitHub repository owner or organization.")] string owner,
        [Description("Repository name.")] string repository,
        [Description("Pull request number.")] int pullNumber,
        [Description("Merge method: merge, squash, or rebase.")] string mergeMethod,
        [Description("Exact user-confirmed phrase: MERGE owner/repository#number. Do not invent this phrase; first ask the user to confirm this specific merge.")] string confirmationPhrase,
        CancellationToken cancellationToken)
    {
        ValidatePullNumber(pullNumber);
        if (!string.Equals(Environment.GetEnvironmentVariable("GITHUB_ALLOW_MERGE"), "true", StringComparison.OrdinalIgnoreCase))
        {
            throw new McpException("Merging is disabled. Set GITHUB_ALLOW_MERGE=true only if you intend to enable the merge tool.");
        }

        var expectedConfirmation = $"MERGE {owner}/{repository}#{pullNumber}";
        if (!string.Equals(confirmationPhrase, expectedConfirmation, StringComparison.Ordinal))
        {
            throw new McpException($"Merge not performed. After explicit user approval, provide exactly: {expectedConfirmation}");
        }

        if (mergeMethod is not ("merge" or "squash" or "rebase"))
        {
            throw new McpException("Merge method must be merge, squash, or rebase.");
        }

        var path = $"{GitHubApiClient.RepositoryPath(owner, repository)}/pulls/{pullNumber}/merge";
        using var result = await github.PutAsync(path, new { merge_method = mergeMethod }, cancellationToken);
        return result.RootElement.GetRawText();
    }

    private static void ValidatePullNumber(int pullNumber)
    {
        if (pullNumber < 1)
        {
            throw new McpException("Pull request number must be positive.");
        }
    }
}
