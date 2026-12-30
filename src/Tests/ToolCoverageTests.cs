using System.Reflection;
using JiraGitHubMcp.Tools;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Xunit;

namespace JiraGitHubMcp.Tests;

public sealed class ToolCoverageTests
{
    /// <summary>Tool tests are named "{tool name}_{behavior}", with the behavior in PascalCase.</summary>
    [Fact]
    public void EveryRegisteredToolHasATest()
    {
        var services = new ServiceCollection();
        services.AddMcpServer().WithToolsFromAssembly(typeof(UtilityTools).Assembly);
        using var provider = services.BuildServiceProvider();
        var toolNames = provider.GetServices<McpServerTool>().Select(tool => tool.ProtocolTool.Name).ToArray();

        var testedNames = typeof(ToolCoverageTests).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null && method.Name.Contains('_'))
            .Select(method => method.Name[..method.Name.LastIndexOf('_')])
            .ToHashSet();

        Assert.NotEmpty(toolNames);
        Assert.Empty(toolNames.Except(testedNames));
    }
}
