using System.Text.Json;
using JiraGitHubMcp.ApiClients;
using ModelContextProtocol;

namespace JiraGitHubMcp.Services;

public sealed class JiraWorkflowService(JiraApiClient jira)
{
    public Task<JsonDocument> SearchIssuesAsync(string jql, int maxResults, CancellationToken cancellationToken) =>
        jira.SearchIssuesAsync(jql, maxResults, cancellationToken);

    public Task<JsonDocument> GetProjectsAsync(CancellationToken cancellationToken) =>
        jira.GetProjectsAsync(cancellationToken);

    public Task<JsonDocument> GetProjectIssueTypesAsync(string projectKey, CancellationToken cancellationToken) =>
        jira.GetProjectIssueTypesAsync(projectKey, cancellationToken);

    public Task<JsonDocument> GetPrioritiesAsync(CancellationToken cancellationToken) =>
        jira.GetPrioritiesAsync(cancellationToken);

    public Task<JsonDocument> GetIssueAsync(string issueKey, CancellationToken cancellationToken) =>
        jira.GetIssueAsync(issueKey, cancellationToken);

    public Task<JsonDocument> UpdateSummaryAsync(
        string issueKey,
        string summary,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 255)
        {
            throw new McpException("The summary must contain 1 to 255 characters.");
        }

        return jira.UpdateIssueAsync(issueKey, new { summary }, cancellationToken);
    }

    public Task<JsonDocument> UpdateDescriptionAsync(
        string issueKey,
        string description,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 32_767)
        {
            throw new McpException("The description must contain 1 to 32,767 characters.");
        }

        return jira.UpdateIssueAsync(
            issueKey,
            new { description = JiraApiClient.CreateAdfDocument(description) },
            cancellationToken);
    }

    public Task<JsonDocument> UpdateLabelsAsync(
        string issueKey,
        string[] labels,
        CancellationToken cancellationToken) =>
        jira.UpdateLabelsAsync(issueKey, labels, cancellationToken);

    public Task<JsonDocument> UpdatePriorityAsync(
        string issueKey,
        string priority,
        CancellationToken cancellationToken) =>
        jira.UpdatePriorityAsync(issueKey, priority, cancellationToken);

    public Task<JsonDocument> UpdateDueDateAsync(
        string issueKey,
        string? dueDate,
        CancellationToken cancellationToken) =>
        jira.UpdateDueDateAsync(issueKey, dueDate, cancellationToken);

    public Task<JsonDocument> UpdateAssigneeAsync(
        string issueKey,
        string? accountId,
        CancellationToken cancellationToken)
    {
        object? assignee = string.IsNullOrWhiteSpace(accountId) ? null : new { accountId };
        return jira.UpdateIssueAsync(issueKey, new { assignee }, cancellationToken);
    }

    public Task<JsonDocument> GetTransitionsAsync(string issueKey, CancellationToken cancellationToken) =>
        jira.GetTransitionsAsync(issueKey, cancellationToken);

    public Task<JsonDocument> TransitionIssueAsync(
        string issueKey,
        string transition,
        CancellationToken cancellationToken) =>
        jira.TransitionIssueAsync(issueKey, transition, cancellationToken);

    public Task<JsonDocument> CreateIssueAsync(
        string projectKey,
        string summary,
        string issueType,
        string? description,
        string? assigneeAccountId,
        CancellationToken cancellationToken) =>
        jira.CreateIssueAsync(projectKey, summary, issueType, description, assigneeAccountId, cancellationToken);

    public Task<JsonDocument> AddCommentAsync(
        string issueKey,
        string comment,
        CancellationToken cancellationToken) =>
        jira.AddCommentAsync(issueKey, comment, cancellationToken);
}
