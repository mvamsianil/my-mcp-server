using System.Text.Json;
using JiraGitHubMcp.Tools;
using ModelContextProtocol;
using Xunit;

namespace JiraGitHubMcp.Tests;

[Collection("GitHub environment")]
public sealed class GitHubWorkflowToolsTests
{
    private const string Response = """{"id":1}""";

    [Fact]
    public async Task github_search_issues_SendsEscapedQueryAndLimit()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.SearchIssues(api.GitHub, "is:open bug", CancellationToken.None, 10);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "search/issues?q=is%3Aopen%20bug&per_page=10", null));
    }

    [Fact]
    public async Task github_get_issue_ReadsIssue()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.GetIssue(api.GitHub, "octo", "repo", 5, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "repos/octo/repo/issues/5", null));
    }

    [Fact]
    public async Task github_create_issue_PostsFieldsAndDefaultsMissingLists()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.CreateIssue(
            api.GitHub, "octo", "repo", "Bug", "Details", ["bug"], null, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "repos/octo/repo/issues",
            """{"title":"Bug","body":"Details","labels":["bug"],"assignees":[]}"""));
    }

    [Fact]
    public async Task github_update_issue_SendsOnlyProvidedFields()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.UpdateIssue(
            api.GitHub, "octo", "repo", 5, null, null, "closed", null, ["alice"], CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Patch, "repos/octo/repo/issues/5",
            """{"state":"closed","assignees":["alice"]}"""));
    }

    [Fact]
    public async Task github_add_issue_comment_PostsComment()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.AddIssueComment(
            api.GitHub, "octo", "repo", 5, "Looks good", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "repos/octo/repo/issues/5/comments", """{"body":"Looks good"}"""));
    }

    [Fact]
    public async Task github_list_pull_requests_SendsFilters()
    {
        using var api = FakeApi.ForGitHub("[]");

        var result = await GitHubWorkflowTools.ListPullRequests(
            api.GitHub, "octo", "repo", "open", "octo:feature", "main", CancellationToken.None);

        Assert.Equal("[]", result);
        api.AssertRequests((HttpMethod.Get,
            "repos/octo/repo/pulls?state=open&per_page=25&head=octo%3Afeature&base=main", null));
    }

    [Fact]
    public async Task github_get_pull_request_ReadsPullRequest()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.GetPullRequest(api.GitHub, "octo", "repo", 42, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Get, "repos/octo/repo/pulls/42", null));
    }

    [Fact]
    public async Task github_get_pull_request_status_CombinesStatusAndChecksForHeadCommit()
    {
        using var api = FakeApi.ForGitHub(
            """{"head":{"sha":"abc123"}}""",
            """{"state":"success"}""",
            """{"total_count":2}""");

        var result = await GitHubWorkflowTools.GetPullRequestStatus(
            api.GitHub, "octo", "repo", 42, CancellationToken.None);

        using var document = JsonDocument.Parse(result);
        Assert.Equal("success", document.RootElement.GetProperty("commitStatus").GetProperty("state").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("checkRuns").GetProperty("total_count").GetInt32());
        api.AssertRequests(
            (HttpMethod.Get, "repos/octo/repo/pulls/42", null),
            (HttpMethod.Get, "repos/octo/repo/commits/abc123/status", null),
            (HttpMethod.Get, "repos/octo/repo/commits/abc123/check-runs?filter=latest", null));
    }

    [Fact]
    public async Task github_list_pull_request_files_ReadsFiles()
    {
        using var api = FakeApi.ForGitHub("[]");

        var result = await GitHubWorkflowTools.ListPullRequestFiles(
            api.GitHub, "octo", "repo", 42, CancellationToken.None);

        Assert.Equal("[]", result);
        api.AssertRequests((HttpMethod.Get, "repos/octo/repo/pulls/42/files?per_page=100", null));
    }

    [Fact]
    public async Task github_update_pull_request_SendsOnlyProvidedFields()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.UpdatePullRequest(
            api.GitHub, "octo", "repo", 42, "New title", null, null, "develop", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Patch, "repos/octo/repo/pulls/42",
            """{"title":"New title","base":"develop"}"""));
    }

    [Fact]
    public async Task github_request_reviewers_PostsUsersAndTeams()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.RequestReviewers(
            api.GitHub, "octo", "repo", 42, ["alice"], ["core"], CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "repos/octo/repo/pulls/42/requested_reviewers",
            """{"reviewers":["alice"],"team_reviewers":["core"]}"""));
    }

    [Fact]
    public async Task github_create_pull_request_PostsBranchesAndText()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.CreatePullRequest(
            api.GitHub, "octo", "repo", "feature", "main", "Add feature", "Details", CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "repos/octo/repo/pulls",
            """{"title":"Add feature","head":"feature","base":"main","body":"Details"}"""));
    }

    [Fact]
    public async Task github_get_pull_request_review_comments_ReadsRequestedPage()
    {
        using var api = FakeApi.ForGitHub("[]");

        var result = await GitHubWorkflowTools.GetPullRequestReviewComments(
            api.GitHub, "octo", "repo", 42, CancellationToken.None, 2);

        Assert.Equal("[]", result);
        api.AssertRequests((HttpMethod.Get, "repos/octo/repo/pulls/42/comments?per_page=100&page=2", null));
    }

    [Fact]
    public async Task github_request_copilot_review_PostsReviewRequest()
    {
        using var api = FakeApi.ForGitHub(Response);

        var result = await GitHubWorkflowTools.RequestCopilotReview(
            api.GitHub, "octo", "repo", 42, CancellationToken.None);

        Assert.Equal(Response, result);
        api.AssertRequests((HttpMethod.Post, "repos/octo/repo/pulls/42/copilot-code-review", "{}"));
    }

    [Fact]
    public async Task github_merge_pull_request_MergesWhenEnabledAndConfirmed()
    {
        using var api = FakeApi.ForGitHub(allowMerge: true, """{"merged":true}""");

        var result = await GitHubWorkflowTools.MergePullRequest(
            api.GitHub, "octo", "repo", 42, "squash", "MERGE octo/repo#42", CancellationToken.None);

        Assert.Equal("""{"merged":true}""", result);
        api.AssertRequests((HttpMethod.Put, "repos/octo/repo/pulls/42/merge", """{"merge_method":"squash"}"""));
    }

    [Theory]
    [InlineData(false, "MERGE octo/repo#42", "squash", "Merging is disabled")]
    [InlineData(true, "merge octo/repo#42", "squash", "Merge not performed")]
    [InlineData(true, "MERGE octo/repo#41", "squash", "Merge not performed")]
    [InlineData(true, "MERGE octo/repo#42", "fast-forward", "Merge method must be")]
    public async Task github_merge_pull_request_SendsNothingWhenAGuardFails(
        bool allowMerge, string confirmation, string mergeMethod, string expectedError)
    {
        using var api = FakeApi.ForGitHub(allowMerge);

        var exception = await Assert.ThrowsAsync<McpException>(() => GitHubWorkflowTools.MergePullRequest(
            api.GitHub, "octo", "repo", 42, mergeMethod, confirmation, CancellationToken.None));

        Assert.StartsWith(expectedError, exception.Message);
        api.AssertRequests();
    }
}
