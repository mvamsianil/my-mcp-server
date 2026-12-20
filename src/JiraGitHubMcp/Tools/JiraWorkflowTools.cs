using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using JiraGitHubMcp.ApiClients;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public static class JiraWorkflowTools
{
    [McpServerTool(Name = "jira_search_issues", ReadOnly = true), Description("Searches Jira issues using JQL and returns a bounded set of common issue fields.")]
    public static async Task<string> JiraSearchIssues(
        JiraApiClient jira,
        [Description("Jira Query Language expression.")] string jql,
        CancellationToken cancellationToken,
        [Description("Maximum number of issues to return, from 1 to 100.")] int maxResults = 25)
    {
        using var result = await jira.SearchIssuesAsync(jql, maxResults, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_list_projects", ReadOnly = true), Description("Lists Jira projects visible to the authenticated user.")]
    public static async Task<string> JiraListProjects(JiraApiClient jira, CancellationToken cancellationToken)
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
    public static async Task<string> JiraListPriorities(JiraApiClient jira, CancellationToken cancellationToken)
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
        [Description("Jira issue key.")] string issueKey,
        [Description("New Jira issue summary/header.")] string summary,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 255)
        {
            throw new McpException("The summary must contain 1 to 255 characters.");
        }
        using var result = await jira.UpdateIssueAsync(issueKey, new { summary }, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined ? "{}" : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_header", Destructive = true), Description("Alias for jira_update_summary that updates the Jira issue header.")]
    public static Task<string> JiraUpdateHeader(JiraApiClient jira, string issueKey, string header, CancellationToken cancellationToken) =>
        JiraUpdateSummary(jira, issueKey, header, cancellationToken);

    [McpServerTool(Name = "jira_update_description", Destructive = true), Description("Updates the Jira issue description. Use only when the user requests the update.")]
    public static async Task<string> JiraUpdateDescription(
        JiraApiClient jira,
        string issueKey,
        [Description("New Jira issue description in plain text.")] string description,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 32767)
        {
            throw new McpException("The description must contain 1 to 32,767 characters.");
        }
        await jira.UpdateIssueAsync(issueKey, new { description = JiraApiClient.CreateAdfDocument(description) }, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_labels", Destructive = true), Description("Replaces the labels on a Jira issue.")]
    public static async Task<string> JiraUpdateLabels(
        JiraApiClient jira,
        string issueKey,
        [Description("Complete replacement list of labels, or an empty list.")] string[] labels,
        CancellationToken cancellationToken)
    {
        await jira.UpdateLabelsAsync(issueKey, labels, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_priority", Destructive = true), Description("Updates a Jira issue priority using its name or id.")]
    public static async Task<string> JiraUpdatePriority(JiraApiClient jira, string issueKey, string priority, CancellationToken cancellationToken)
    {
        await jira.UpdatePriorityAsync(issueKey, priority, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_due_date", Destructive = true), Description("Sets or clears a Jira issue due date.")]
    public static async Task<string> JiraUpdateDueDate(JiraApiClient jira, string issueKey, string? dueDate, CancellationToken cancellationToken)
    {
        await jira.UpdateDueDateAsync(issueKey, dueDate, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_update_assignee", Destructive = true), Description("Updates or unassigns a Jira issue assignee.")]
    public static async Task<string> JiraUpdateAssignee(JiraApiClient jira, string issueKey, string? accountId, CancellationToken cancellationToken)
    {
        object assignee = string.IsNullOrWhiteSpace(accountId) ? null! : new { accountId };
        await jira.UpdateIssueAsync(issueKey, new { assignee }, cancellationToken);
        return "{}";
    }

    [McpServerTool(Name = "jira_get_transitions", ReadOnly = true), Description("Lists the status transitions available for a Jira issue.")]
    public static async Task<string> JiraGetTransitions(JiraApiClient jira, string issueKey, CancellationToken cancellationToken)
    {
        using var result = await jira.GetTransitionsAsync(issueKey, cancellationToken);
        return result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_update_status", Destructive = true), Description("Changes a Jira issue status through an available workflow transition.")]
    public static async Task<string> JiraUpdateStatus(JiraApiClient jira, string issueKey, string transition, CancellationToken cancellationToken)
    {
        using var result = await jira.TransitionIssueAsync(issueKey, transition, cancellationToken);
        return result.RootElement.ValueKind == JsonValueKind.Undefined ? "{}" : result.RootElement.GetRawText();
    }

    [McpServerTool(Name = "jira_transition_issue", Destructive = true), Description("Alias for jira_update_status that applies a Jira workflow transition.")]
    public static Task<string> JiraTransitionIssue(JiraApiClient jira, string issueKey, string transition, CancellationToken cancellationToken) =>
        JiraUpdateStatus(jira, issueKey, transition, cancellationToken);

    [McpServerTool(Name = "jira_create_issue", Destructive = true), Description("Creates a Jira Cloud issue.")]
    public static async Task<string> JiraCreateIssue(
        JiraApiClient jira,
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

    [McpServerTool(Name = "jira_add_comment", Destructive = true), Description("Adds a comment to a Jira Cloud issue.")]
    public static async Task<string> JiraAddComment(JiraApiClient jira, string issueKey, string comment, CancellationToken cancellationToken)
    {
        using var result = await jira.AddCommentAsync(issueKey, comment, cancellationToken);
        return result.RootElement.GetRawText();
    }
}
