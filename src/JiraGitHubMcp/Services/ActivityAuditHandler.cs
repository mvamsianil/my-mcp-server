using System.Net;

namespace JiraGitHubMcp.Services;

public sealed class ActivityAuditHandler(LocalActivityLog activityLog) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var requestContent = (string?)null;
        var responseContent = (string?)null;
        var outcome = "failed";
        var errorType = (string?)null;
        var errorDetails = (string?)null;
        var statusCode = (HttpStatusCode?)null;

        try
        {
            requestContent = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            var response = await base.SendAsync(request, cancellationToken);
            statusCode = response.StatusCode;
            responseContent = response.Content is null
                ? null
                : await response.Content.ReadAsStringAsync(cancellationToken);
            outcome = response.IsSuccessStatusCode ? "success" : "error";
            return response;
        }
        catch (OperationCanceledException)
        {
            outcome = "cancelled";
            errorType = nameof(OperationCanceledException);
            throw;
        }
        catch (Exception exception)
        {
            errorType = exception.GetType().Name;
            errorDetails = exception.Message;
            throw;
        }
        finally
        {
            await activityLog.TryWriteAsync(
                "HTTP",
                request.Method.Method,
                LocalActivityLog.RedactUrl(request.RequestUri?.ToString()),
                requestContent,
                responseContent,
                outcome,
                errorType ?? (statusCode.HasValue && !IsSuccess(statusCode.Value) ? $"HTTP_{(int)statusCode.Value}" : null),
                CancellationToken.None,
                errorDetails);
        }
    }

    private static bool IsSuccess(HttpStatusCode statusCode) =>
        (int)statusCode is >= 200 and <= 299;
}
