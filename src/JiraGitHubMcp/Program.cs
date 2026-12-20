using JiraGitHubMcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using JiraGitHubMcp.Tools;
using JiraGitHubMcp.ApiClients;
using JiraGitHubMcp.Prompts;
using JiraGitHubMcp.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddJsonConsole(options =>
{
    options.TimestampFormat = "O";
    options.UseUtcTimestamp = true;
});
builder.Services.Configure<ConsoleLoggerOptions>(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddSingleton<LocalActivityLog>();
builder.Services.AddTransient<ActivityAuditHandler>();
builder.Services.AddHttpClient<GitHubApiClient>().AddHttpMessageHandler<ActivityAuditHandler>();
builder.Services.AddHttpClient<JiraApiClient>().AddHttpMessageHandler<ActivityAuditHandler>();
builder.Services.AddHttpClient<ConfluenceApiClient>().AddHttpMessageHandler<ActivityAuditHandler>();
builder.Services.AddTransient<GitHubWorkflowService>();
builder.Services.AddTransient<JiraWorkflowService>();
builder.Services.AddTransient<ConfluenceWorkflowService>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithRequestFilters(filters => filters
        .AddCallToolFilter(McpToolAuditFilter.CreateToolFilter())
        .AddGetPromptFilter(McpToolAuditFilter.CreatePromptFilter())
        .AddReadResourceFilter(McpToolAuditFilter.CreateResourceFilter()))
    .WithToolsFromAssembly()
    .WithPrompts<CodeReviewPrompts>()
    .WithPrompts<JiraAnalysisPrompts>()
    .WithTools<UtilityTools>();

await builder.Build().RunAsync();
