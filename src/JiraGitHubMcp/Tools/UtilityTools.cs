using System.ComponentModel;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Tools;

[McpServerToolType]
public class UtilityTools
{
    [McpServerTool]
    [Description("Returns the current UTC date and time in ISO 8601 format.")]
    public static string GetCurrentTime()
    {
        return DateTimeOffset.UtcNow.ToString("O");
    }
}
