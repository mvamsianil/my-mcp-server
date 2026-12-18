# Jira + GitHub workflow MCP server

A local .NET 10 MCP server for using Jira Cloud and GitHub from VS Code Copilot.
Copilot edits the currently open repository; this server provides issue and pull
request tools. It does not read or write project files, run shell commands, or
push branches.

## Tools

- `jira_search_issues`: search issues with JQL (up to 100 results per call).
- `jira_list_projects`: list Jira projects visible to the account.
- `jira_get_project_issue_types`: list issue types available in a project.
- `jira_list_priorities`: list Jira priorities.
- `jira_get_issue`: read issue details from Jira Cloud.
- `jira_update_summary`: update the issue summary/header.
- `jira_update_header`: alias for updating the issue summary/header.
- `jira_update_description`: update the issue description.
- `jira_update_labels`: replace the issue's labels.
- `jira_update_priority`: update priority by name or id.
- `jira_update_due_date`: set or clear the due date.
- `jira_update_assignee`: update or unassign the issue assignee.
- `jira_get_transitions`: list available workflow transitions.
- `jira_update_status`: change status through an available transition.
- `jira_transition_issue`: alias for changing status.
- `jira_create_issue`: create a Jira Cloud issue.
- `jira_add_comment`: post a user-requested comment to a Jira issue.
- `github_create_pull_request`: create a PR from a branch that has already been
  pushed.
- `github_get_pull_request_review_comments`: retrieve review feedback, including
  Copilot comments and severity where available.
- `github_request_copilot_review`: request a Copilot code review.
- `github_merge_pull_request`: merge a PR only when both the opt-in environment
  variable and a user-confirmation phrase are provided.

## Requirements and credentials

Install the .NET 10 SDK. Set these environment variables in the environment
that launches VS Code (restart VS Code after changing user-level variables):

| Variable | Value |
| --- | --- |
| `GITHUB_TOKEN` | GitHub fine-grained personal access token with access to the target repository and the required pull-request permissions. |
| `JIRA_BASE_URL` | Jira Cloud site URL, for example `https://example.atlassian.net`. |
| `JIRA_EMAIL` | Email address for the Jira account used by the API token. |
| `JIRA_API_TOKEN` | Atlassian API token for that account. |
| `GITHUB_ALLOW_MERGE` | Optional. Set to `true` to enable the merge tool; unset/false disables it. |

Never put tokens in `.mcp.json`, source code, or a checked-in `.env` file. Jira
uses HTTPS and Jira Cloud REST API v3. GitHub calls use `api.github.com`.

The GitHub token should be scoped to only the repositories and operations you
need. GitHub may require a `Pull requests: write` permission for PR creation
and merging, plus permissions to read PR reviews/comments and request Copilot
reviews. The Jira account needs permission to browse issues; comment posting
also requires permission to add comments.

## Run and connect in VS Code

From this folder, run `dotnet restore` and `dotnet run --project
src/JiraGitHubMcp/JiraGitHubMcp.csproj` to start the stdio server manually.
VS Code Copilot can use the checked-in `.mcp.json` when this project is the
workspace. To use the server while another repository is open, add it as a
Copilot Global MCP server in **Chat: Open Customizations** → **MCP Servers**.
Use command `dotnet`, arguments `run --project C:\Dev\my-mcp-server\src\JiraGitHubMcp\JiraGitHubMcp.csproj`,
and make the tool list above available. Configure credentials in the
environment that starts the server; do not paste them into shared config.

After connecting, try a read-only call first, for example:

> Use the Jira/GitHub MCP server to read Jira issue PROJ-123. Do not change
> anything.

## Suggested workflow

1. Ask Copilot to read the Jira issue and implement the requested change in the
   currently open application repository.
2. Review the diff and tests. Create a feature branch, commit the intended
   changes, and push it using your normal Git workflow.
3. Use `github_create_pull_request` to open a PR, linking the Jira issue in its
   title or description.
4. Use `github_request_copilot_review`, then retrieve and assess review comments.
   Ask Copilot to address valid feedback in the application repo, test the
   changes, and push an update.
5. Merge only after reviewing the final diff and checks. Ask the user for
   explicit confirmation of that specific PR, then call the merge tool with
   the exact phrase `MERGE owner/repository#number`. The tool also requires
   `GITHUB_ALLOW_MERGE=true`.
6. If requested, use `jira_add_comment` to post the resulting PR link or status.

The server does not automatically trust or apply review comments, edit files,
run builds, create commits, push changes, or merge without both merge gates.
=======
# my-mcp-server
My first MCP server which can connect to Jira, Confluence, Github and do operations 
>>>>>>> f28407f5fcf04ef2211a0664ff233e117a1cc057
