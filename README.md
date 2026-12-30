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
- `github_search_issues`: search GitHub issues and pull requests.
- `github_get_issue`: read a GitHub issue.
- `github_create_issue`: create a GitHub issue.
- `github_update_issue`: update issue fields, state, labels, or assignees.
- `github_add_issue_comment`: add a comment to an issue or pull request.
- `github_list_pull_requests`: list pull requests.
- `github_get_pull_request`: read pull request details.
- `github_get_pull_request_status`: read the combined commit status and check runs.
- `github_list_pull_request_files`: list changed pull request files.
- `github_update_pull_request`: update pull request fields or close/reopen it.
- `github_request_reviewers`: request user or team reviewers.
- `github_create_pull_request`: create a PR from a branch that has already been
  pushed.
- `github_get_pull_request_review_comments`: retrieve review feedback, including
  Copilot comments and severity where available.
- `github_request_copilot_review`: request a Copilot code review.
- `github_merge_pull_request`: merge a PR only when both the opt-in environment
  variable and a user-confirmation phrase are provided.
- `confluence_search`: search Confluence pages using CQL.
- `confluence_list_spaces`: list visible Confluence spaces.
- `confluence_get_page`: read a Confluence page and its storage-format content.
- `confluence_create_page`: create a Confluence page.
- `confluence_update_page`: update a Confluence page.
- `confluence_add_comment`: add a comment to a Confluence page.

## Requirements and credentials

Install the .NET 10 SDK or newer. `global.json` requires SDK 10.0.100 or newer.
Set these environment variables in the environment that launches VS Code
(restart VS Code after changing user-level variables):

| Variable | Value |
| --- | --- |
| `GITHUB_TOKEN` | GitHub fine-grained personal access token with access to the target repository and the required pull-request permissions. |
| `JIRA_BASE_URL` | Jira Cloud site URL, for example `https://example.atlassian.net`. |
| `JIRA_EMAIL` | Email address for the Jira account used by the API token. |
| `JIRA_API_TOKEN` | Atlassian API token for that account. |
| `GITHUB_ALLOW_MERGE` | Optional. Set to `true` to enable the merge tool; unset/false disables it. |
| `CONFLUENCE_BASE_URL` | Confluence Cloud site URL, for example `https://example.atlassian.net`. |
| `CONFLUENCE_EMAIL` | Email address for the Atlassian account used by the API token. |
| `CONFLUENCE_API_TOKEN` | Atlassian API token for the Confluence account. |

Never put tokens in `.mcp.json`, source code, or a checked-in `.env` file. Jira
uses HTTPS and Jira Cloud REST API v3. GitHub calls use `api.github.com`.

The GitHub token should be scoped to only the repositories and operations you
need. GitHub may require a `Pull requests: write` permission for PR creation
and merging, `Checks: read` for check-run status, plus permissions to read PR
reviews/comments and request Copilot reviews. The Jira account needs permission
to browse issues; comment posting also requires permission to add comments.

## Run and connect in VS Code

The checked-in `.mcp.json` starts the server through `run-mcp.ps1`. The script
builds the root `JiraGitHubMcp.slnx` solution, runs its tests, and launches the
stdio server only if both steps succeed. Build and test output is sent to
stderr so it does not interfere with the MCP protocol on stdout. Run
`.\run-mcp.ps1` to start the server manually. To use it while another
repository is open, add it as a
Copilot Global MCP server in **Chat: Open Customizations** → **MCP Servers**.
Use command `powershell.exe` and arguments
`-NoProfile -NonInteractive -ExecutionPolicy Bypass -File C:\Dev\my-mcp-server\run-mcp.ps1`,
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

## Tests and validation

The app and test projects are included in `JiraGitHubMcp.slnx`. Build the
solution and run all its tests with:

```powershell
dotnet build JiraGitHubMcp.slnx
dotnet test JiraGitHubMcp.slnx
```

The VS Code MCP launch configuration runs the build and tests automatically
before starting the server. If either fails, the server is not launched.

After connecting the MCP server, start with read-only checks: search Jira,
read a GitHub issue or pull request, and search or read a Confluence page.
Verify that returned identifiers and content match the requested records.

Validate write tools only against records where changes are intended. Check the
result in Jira, GitHub, or Confluence after each operation. For pull requests,
review the final diff, checks, and review comments before merging; merging
requires both `GITHUB_ALLOW_MERGE=true` and the exact user-confirmed phrase.

## Workflow automation

The server exposes tools that Copilot can coordinate, but it does not run
background jobs or automatically sync Jira, GitHub, and Confluence. A user can
ask Copilot to:

1. Read a Jira issue and related Confluence documentation.
2. Implement and test the change in the currently open application repository.
3. Create a pull request from a branch that has already been pushed, including
   the Jira issue key in the title or description.
4. Request a Copilot review, inspect the comments and checks, and make any
   accepted changes in the application repository.
5. Post the resulting PR link or status to Jira when requested.
6. Merge only after reviewing the final PR and obtaining explicit confirmation.

All changes are initiated by tool calls; review comments are not applied
automatically, and the server does not edit repositories, run application
tests, commit, push, or merge on its own.

## Audit and observability

The server writes a text log file for each MCP tool, prompt, resource, and
outgoing Jira, GitHub, or Confluence API activity under `src/Logs/`. Successful
activities use `Log_YYYYMMDDHHMMSSffff.txt`; failed activities use
`ErrorLog_YYYYMMDDHHMMSSffff.txt`. Timestamps in file contents are UTC.

Logs include full activity content, including prompt arguments, API URLs,
request bodies, response bodies, and sanitized error details. Credential
headers are never logged; credential-like JSON fields and configured API-token
values are redacted. To limit accumulation, the server checks log retention at
most once every 24 hours, deletes files older than 30 days, and keeps no more
than the newest 5,000 activity logs. Because logs may contain private issue,
page, or code content, keep the folder access-controlled. The folder is ignored
by Git.

Maven Score:
[![M8ven Score](https://m8ven.ai/badge/mcp/mvamsianil-my-mcp-server-mu36yu?v=95fc3c9609a334fc8b3cfa4ff4b0f4d0)](https://m8ven.ai/mcp/mvamsianil-my-mcp-server-mu36yu?s=readme)
