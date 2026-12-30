using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using JiraGitHubMcp.Services;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class JiraWorkflowTools
{
    [McpServerTool(Name = "jira_search_issues", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Searches Jira issues using JQL and returns a bounded set of common issue fields.")]
    public static async Task<string> JiraSearchIssues(
        JiraWorkflowService jira,
        [Description("Jira Query Language expression.")] string jql,
        CancellationToken cancellationToken,
        [Description("Maximum number of issues to return, from 1 to 100.")] int maxResults = 25)
    {
        using var result = await jira.SearchIssuesAsync(jql, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_list_projects", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Lists Jira projects visible to the authenticated user.")]
    public static async Task<string> JiraListProjects(JiraWorkflowService jira, CancellationToken cancellationToken)
    {
        using var result = await jira.GetProjectsAsync(cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_get_project_issue_types", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Lists issue types available for creating issues in a Jira project.")]
    public static async Task<string> JiraGetProjectIssueTypes(
        JiraWorkflowService jira,
        [Description("Jira project key, for example ENG.")] string projectKey,
        CancellationToken cancellationToken)
    {
        using var result = await jira.GetProjectIssueTypesAsync(projectKey, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_list_priorities", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Lists Jira priorities available to the authenticated user.")]
    public static async Task<string> JiraListPriorities(JiraWorkflowService jira, CancellationToken cancellationToken)
    {
        using var result = await jira.GetPrioritiesAsync(cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_get_issue", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Reads a Jira Cloud issue's summary, status, description, assignee, and reporter.")]
    public static async Task<string> JiraGetIssue(
        JiraWorkflowService jira,
        [Description("Jira issue key, for example PROJ-123.")] string issueKey,
        CancellationToken cancellationToken)
    {
        using var issue = await jira.GetIssueAsync(issueKey, cancellationToken);
        return issue.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_summary", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Updates the Jira issue summary/header. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateSummary(
        JiraWorkflowService jira,
        [Description("Jira issue key.")] string issueKey,
        [Description("New Jira issue summary/header.")] string summary,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateSummaryAsync(issueKey, summary, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined ? "{}" : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_header", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Alias for jira_update_summary that updates the Jira issue header.")]
    public static Task<string> JiraUpdateHeader(JiraWorkflowService jira, string issueKey, string header, CancellationToken cancellationToken) =>
        JiraUpdateSummary(jira, issueKey, header, cancellationToken);

    [McpServerTool(Name = "jira_update_description", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Updates the Jira issue description. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateDescription(
        JiraWorkflowService jira,
        string issueKey,
        [Description("New Jira issue description in plain text.")] string description,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateDescriptionAsync(issueKey, description, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_labels", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Replaces the labels on a Jira issue.")]
    public static async Task<string> JiraUpdateLabels(
        JiraWorkflowService jira,
        string issueKey,
        [Description("Complete replacement list of labels, or an empty list.")] string[] labels,
        CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateLabelsAsync(issueKey, labels, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_priority", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Updates a Jira issue priority using its name or id.")]
    public static async Task<string> JiraUpdatePriority(JiraWorkflowService jira, string issueKey, string priority, CancellationToken cancellationToken)
    {
        using var result = await jira.UpdatePriorityAsync(issueKey, priority, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_due_date", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Sets or clears a Jira issue due date.")]
    public static async Task<string> JiraUpdateDueDate(JiraWorkflowService jira, string issueKey, string? dueDate, CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateDueDateAsync(issueKey, dueDate, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_assignee", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true), Description("Updates or unassigns a Jira issue assignee.")]
    public static async Task<string> JiraUpdateAssignee(JiraWorkflowService jira, string issueKey, string? accountId, CancellationToken cancellationToken)
    {
        using var result = await jira.UpdateAssigneeAsync(issueKey, accountId, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_get_transitions", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true), Description("Lists the status transitions available for a Jira issue.")]
    public static async Task<string> JiraGetTransitions(JiraWorkflowService jira, string issueKey, CancellationToken cancellationToken)
    {
        using var result = await jira.GetTransitionsAsync(issueKey, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_status", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true), Description("Changes a Jira issue status through an available workflow transition.")]
    public static async Task<string> JiraUpdateStatus(JiraWorkflowService jira, string issueKey, string transition, CancellationToken cancellationToken)
    {
        using var result = await jira.TransitionIssueAsync(issueKey, transition, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined ? "{}" : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_transition_issue", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true), Description("Alias for jira_update_status that applies a Jira workflow transition.")]
    public static Task<string> JiraTransitionIssue(JiraWorkflowService jira, string issueKey, string transition, CancellationToken cancellationToken) =>
        JiraUpdateStatus(jira, issueKey, transition, cancellationToken);

    [McpServerTool(Name = "jira_create_issue", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true), Description("Creates a Jira Cloud issue.")]
    public static async Task<string> JiraCreateIssue(
        JiraWorkflowService jira,
        string projectKey,
        string summary,
        string issueType,
        string? description,
        string? assigneeAccountId,
        CancellationToken cancellationToken)
    {
        using var result = await jira.CreateIssueAsync(projectKey, summary, issueType, description, assigneeAccountId, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_add_comment", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true), Description("Adds a comment to a Jira Cloud issue.")]
    public static async Task<string> JiraAddComment(JiraWorkflowService jira, string issueKey, string comment, CancellationToken cancellationToken)
    {
        using var result = await jira.AddCommentAsync(issueKey, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }
}
