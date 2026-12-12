
using System.ComponentModel;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Services;

[McpServerPromptType]
public class CodeReviewPrompts
{
    [McpServerPrompt,
     Description("Reviews .NET code for quality, security and performance.")]
    public static ChatMessage ReviewDotNetCodeV1(
        [Description("C# source code to review")]
        string code,

        [Description("Review focus: security, performance, quality or all")]
        string focus = "all")
    {
        var prompt = $"""
        You are a Senior .NET Technical Architect.

        Review the following C# code.

        Review focus: {focus}

        Evaluate:
        1. Code quality and SOLID principles.
        2. Performance and memory usage.
        3. Exception handling.
        4. Logging and observability.
        5. Security vulnerabilities.
        6. Async/await implementation.
        7. Dependency injection.

        Return:
        - Executive summary
        - Critical findings
        - Recommended improvements
        - Suggested corrected code

        Source code:

        ```csharp
        {code}
        ```
        """;

        return new ChatMessage(ChatRole.User, prompt);
    }

    [McpServerPrompt]
    [Description("Reviews .NET source code for quality, security and performance.")]
    public static ChatMessage ReviewDotNetCodeV2(
        [Description("Review focus: security, performance, quality or all")]
        string focus,

        [Description("C# source code to review")]
        string code,

        [Description("Framework and runtime")]
        string framework,

        [Description("Relevant engineering standards")]
        string standards)
    {
        var arguments = new Dictionary<string, string>
        {
            ["focus"] = focus,
            ["code"] = code,
            ["framework"] = framework,
            ["standards"] = standards
        };

        var prompt = PromptTemplateLoader.Load(
            "CodeReview.md",
            arguments);

        return new ChatMessage(ChatRole.User, prompt);
    }
}
