
using System.ComponentModel;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Services;

[McpServerPromptType]
public class JiraAnalysisPrompts
{
    [McpServerPrompt]
    [Description("Analyses a Jira story and identifies technical gaps before development.")]
    public static ChatMessage AnalyseJiraStory(
        [Description("Jira issue key")] string issue_key,
        [Description("Story title")] string title,
        [Description("Story description")] string description,
        [Description("Acceptance criteria")] string acceptance_criteria,
        [Description("Relevant system context")] string system_context)
    {
        var arguments = new Dictionary<string, string>
        {
            ["issue_key"] = issue_key,
            ["title"] = title,
            ["description"] = description,
            ["acceptance_criteria"] = acceptance_criteria,
            ["system_context"] = system_context
        };

        var prompt = PromptTemplateLoader.Load(
            "JiraAnalysis.md",
            arguments);

        return new ChatMessage(ChatRole.User, prompt);
    }
}
