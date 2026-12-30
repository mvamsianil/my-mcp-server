using JiraGitHubMcp.Tools;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("Jira environment")]
public sealed class JiraWorkflowToolsTests
{
    private const string Response = """{"id":"1"}""";
    private const string Transitions = """{"transitions":[{"id":"21","name":"To Do"},{"id":"31","name":"Done"}]}""";

    [Fact]
    public async Task jira_search_issues_PostsJqlAndLimit()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraSearchIssues(api.Jira, "project = DEMO", CancellationToken.None, 10);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "search/jql", """
            {"jql":"project = DEMO","maxResults":10,
             "fields":["summary","status","assignee","issuetype","priority","updated"]}
            """));
    }

    [Fact]
    public async Task jira_list_projects_ReadsProjects()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraListProjects(api.Jira, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "project/search?startAt=0&maxResults=50", null));
    }

    [Fact]
    public async Task jira_get_project_issue_types_ReadsTypesForProject()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraGetProjectIssueTypes(api.Jira, "DEMO", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "issue/createmeta/DEMO/issuetypes", null));
    }

    [Fact]
    public async Task jira_list_priorities_ReadsPriorities()
    {
        using var api = FakeApi.ForJira("[]");

        var result = await JiraWorkflowTools.JiraListPriorities(api.Jira, CancellationToken.None);

        Assert.Equal("[]", result);
        api.AssertRequests((HttpMethod.Get, "priority", null));
    }

    [Fact]
    public async Task jira_get_issue_ReadsSelectedFields()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraGetIssue(api.Jira, "DEMO-1", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get,
            "issue/DEMO-1?fields=summary,status,description,assignee,reporter,issuetype,priority,labels,duedate,project",
            null));
    }

    [Fact]
    public async Task jira_update_summary_PutsSummary()
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateSummary(api.Jira, "DEMO-1", "New", CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", """{"fields":{"summary":"New"}}"""));
    }

    [Fact]
    public async Task jira_update_header_UpdatesSummary()
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateHeader(api.Jira, "DEMO-1", "New", CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", """{"fields":{"summary":"New"}}"""));
    }

    [Fact]
    public async Task jira_update_description_PutsAtlassianDocument()
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateDescription(api.Jira, "DEMO-1", "Text", CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", """
            {"fields":{"description":{"type":"doc","version":1,
             "content":[{"type":"paragraph","content":[{"type":"text","text":"Text"}]}]}}}
            """));
    }

    [Fact]
    public async Task jira_update_labels_ReplacesLabels()
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateLabels(api.Jira, "DEMO-1", ["a", "b"], CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", """{"fields":{"labels":["a","b"]}}"""));
    }

    [Theory]
    [InlineData("High", """{"fields":{"priority":{"name":"High"}}}""")]
    [InlineData("2", """{"fields":{"priority":{"id":"2"}}}""")]
    public async Task jira_update_priority_AcceptsNameOrId(string priority, string expectedBody)
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdatePriority(api.Jira, "DEMO-1", priority, CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", expectedBody));
    }

    [Theory]
    [InlineData("2026-12-31", """{"fields":{"duedate":"2026-12-31"}}""")]
    [InlineData(null, """{"fields":{"duedate":null}}""")]
    public async Task jira_update_due_date_SetsOrClearsDate(string? dueDate, string expectedBody)
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateDueDate(api.Jira, "DEMO-1", dueDate, CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", expectedBody));
    }

    [Theory]
    [InlineData("abc", """{"fields":{"assignee":{"accountId":"abc"}}}""")]
    [InlineData(null, """{"fields":{"assignee":null}}""")]
    public async Task jira_update_assignee_AssignsOrUnassigns(string? accountId, string expectedBody)
    {
        using var api = FakeApi.ForJira("");

        var result = await JiraWorkflowTools.JiraUpdateAssignee(api.Jira, "DEMO-1", accountId, CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests((HttpMethod.Put, "issue/DEMO-1", expectedBody));
    }

    [Fact]
    public async Task jira_get_transitions_ReadsTransitions()
    {
        using var api = FakeApi.ForJira(Transitions);

        var result = await JiraWorkflowTools.JiraGetTransitions(api.Jira, "DEMO-1", CancellationToken.None);

        Assert.Equal(Transitions, result);
        api.AssertRequests((HttpMethod.Get, "issue/DEMO-1/transitions", null));
    }

    [Fact]
    public async Task jira_update_status_ResolvesTransitionNameToId()
    {
        using var api = FakeApi.ForJira(Transitions, "");

        var result = await JiraWorkflowTools.JiraUpdateStatus(api.Jira, "DEMO-1", "done", CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests(
            (HttpMethod.Get, "issue/DEMO-1/transitions", null),
            (HttpMethod.Post, "issue/DEMO-1/transitions", """{"transition":{"id":"31"}}"""));
    }

    [Fact]
    public async Task jira_transition_issue_AcceptsTransitionId()
    {
        using var api = FakeApi.ForJira(Transitions, "");

        var result = await JiraWorkflowTools.JiraTransitionIssue(api.Jira, "DEMO-1", "21", CancellationToken.None);

        Assert.Equal("{}", result);
        api.AssertRequests(
            (HttpMethod.Get, "issue/DEMO-1/transitions", null),
            (HttpMethod.Post, "issue/DEMO-1/transitions", """{"transition":{"id":"21"}}"""));
    }

    [Fact]
    public async Task jira_create_issue_PostsFieldsAndOmitsMissingDescription()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraCreateIssue(
            api.Jira, "DEMO", "New task", "Task", null, "abc", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "issue", """
            {"fields":{"project":{"key":"DEMO"},"summary":"New task","issuetype":{"name":"Task"},
             "assignee":{"accountId":"abc"}}}
            """));
    }

    [Fact]
    public async Task jira_add_comment_PostsAtlassianDocument()
    {
        using var api = FakeApi.ForJira(Response);

        var result = await JiraWorkflowTools.JiraAddComment(api.Jira, "DEMO-1", "Hello", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "issue/DEMO-1/comment", """
            {"body":{"type":"doc","version":1,
             "content":[{"type":"paragraph","content":[{"type":"text","text":"Hello"}]}]}}
            """));
    }
}
