using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace JiraGitHubMcp.Services;

public static class McpToolAuditFilter
{
    public static McpRequestFilter<CallToolRequestParams, CallToolResult> CreateToolFilter() =>
        Create<CallToolRequestParams, CallToolResult>(
            "tool",
            parameters => parameters.Name,
            result => result.IsError == true);

    public static McpRequestFilter<GetPromptRequestParams, GetPromptResult> CreatePromptFilter() =>
        Create<GetPromptRequestParams, GetPromptResult>("prompt", parameters => parameters.Name);

    public static McpRequestFilter<ReadResourceRequestParams, ReadResourceResult> CreateResourceFilter() =>
        Create<ReadResourceRequestParams, ReadResourceResult>("resource", parameters => parameters.Uri);

    private static McpRequestFilter<TParams, TResult> Create<TParams, TResult>(
        string activity,
        Func<TParams, string> operation,
        Func<TResult, bool>? isError = null) =>
        next => async (request, cancellationToken) =>
        {
            var activityLog = request.Services?.GetRequiredService<LocalActivityLog>()
                ?? throw new InvalidOperationException("Activity logging services are unavailable.");
            var requestContent = LocalActivityLog.SerializeForLog(request.Params);
            var outcome = "error";
            string? failureType = null;
            string? failureDetails = null;
            string? responseContent = null;

            try
            {
                var result = await next(request, cancellationToken);
                outcome = isError?.Invoke(result) == true ? "error" : "success";
                responseContent = LocalActivityLog.SerializeForLog(result);
                return result;
            }
            catch (OperationCanceledException)
            {
                outcome = "cancelled";
                failureType = nameof(OperationCanceledException);
                throw;
            }
            catch (Exception exception)
            {
                failureType = exception.GetType().Name;
                failureDetails = exception.Message;
                throw;
            }
            finally
            {
                await activityLog.TryWriteAsync(
                    activity,
                    operation(request.Params),
                    url: null,
                    requestContent,
                    responseContent,
                    outcome,
                    failureType,
                    CancellationToken.None,
                    failureDetails);
            }
        };
}
