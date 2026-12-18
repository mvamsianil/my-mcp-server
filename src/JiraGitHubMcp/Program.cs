using JiraGitHubMcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using JiraGitHubMcp.Tools;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Prompts;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddHttpClient<GitHubApiClient>();
builder.Services.AddHttpClient<JiraApiClient>();
builder.Services.AddHttpClient<ConfluenceApiClient>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPrompts<CodeReviewPrompts>()
    .WithPrompts<JiraAnalysisPrompts>()
    .WithTools<UtilityTools>();

await builder.Build().RunAsync();
