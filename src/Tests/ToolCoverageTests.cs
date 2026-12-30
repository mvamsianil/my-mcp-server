using System.Reflection;
using JiraGitHubMcp.Tools;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Xunit;

namespace JiraGitHubMcp.Tests;

public sealed class ToolCoverageTests
{
    /// <summary>Tool tests are named "{tool name}_{behavior}", with the behavior in PascalCase.</summary>
    [Fact]
    public void EveryRegisteredToolHasATest()
    {
        var toolNames = GetRegisteredTools().Select(tool => tool.Name).ToArray();

        var testedNames = typeof(ToolCoverageTests).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null && method.Name.Contains('_'))
            .Select(method => method.Name[..method.Name.LastIndexOf('_')])
            .ToHashSet();

        Assert.NotEmpty(toolNames);
        Assert.Empty(toolNames.Except(testedNames));
    }

    [Fact]
    public void EveryRegisteredToolDeclaresConsistentHints()
    {
        var tools = GetRegisteredTools();

        Assert.NotEmpty(tools);
        Assert.All(tools, tool =>
        {
            var hints = tool.Annotations;
            Assert.NotNull(hints);
            Assert.NotNull(hints.ReadOnlyHint);
            Assert.NotNull(hints.DestructiveHint);
            Assert.NotNull(hints.IdempotentHint);
            Assert.NotNull(hints.OpenWorldHint);
            Assert.False(hints.ReadOnlyHint.Value && hints.DestructiveHint.Value, "A read-only tool cannot be destructive.");
        });
    }

    private static Tool[] GetRegisteredTools()
    {
        var services = new ServiceCollection();
        services.AddMcpServer().WithToolsFromAssembly(typeof(UtilityTools).Assembly);
        using var provider = services.BuildServiceProvider();
        return provider.GetServices<McpServerTool>().Select(tool => tool.ProtocolTool).ToArray();
    }
}
