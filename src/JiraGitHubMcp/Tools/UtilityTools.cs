using System.ComponentModel;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public class UtilityTools
{
    [McpServerTool(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the current UTC date and time in ISO 8601 format.")]
    public static string GetCurrentTime()
    {
        return DateTimeOffset.UtcNow.ToString("O");
    }
}
