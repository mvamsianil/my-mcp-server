using JiraGitHubMcp;
using JiraGitHubMcp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using JiraGitHubMcp.Tools;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddHttpClient<GitHubApiClient>();
builder.Services.AddHttpClient<JiraApiClient>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPrompts<CodeReviewPrompts>()
    .WithPrompts<JiraAnalysisPrompts>()
    .WithTools<UtilityTools>();

await builder.Build().RunAsync();
