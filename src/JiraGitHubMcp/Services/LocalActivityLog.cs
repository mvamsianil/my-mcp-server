using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace JiraGitHubMcp.Services;

public sealed class LocalActivityLog(ILogger<LocalActivityLog> logger)
{
    private static readonly SemaphoreSlim WriteLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Regex SensitiveName = new(
        "token|password|secret|authorization|api[_-]?key|access[_-]?key|private[_-]?key|credential",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task TryWriteAsync(
        string activity,
        string operation,
        string? url,
        string? requestContent,
        string? responseContent,
        string outcome,
        string? errorType = null,
        CancellationToken cancellationToken = default,
        string? errorDetails = null)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var record = new StringBuilder()
            .AppendLine($"TimestampUtc: {timestamp:O}")
            .AppendLine($"Activity: {activity}")
            .AppendLine($"Operation: {operation}")
            .AppendLine($"URL: {RedactContent(RedactUrl(url))}")
            .AppendLine($"Outcome: {outcome}")
            .AppendLine($"ErrorType: {errorType ?? "none"}")
            .AppendLine($"ErrorDetails: {RedactContent(errorDetails)}")
            .AppendLine("Request:")
            .AppendLine(RedactContent(requestContent))
            .AppendLine("Response:")
            .AppendLine(RedactContent(responseContent))
            .ToString();

        var isError = !string.Equals(outcome, "success", StringComparison.Ordinal);
        var filePrefix = isError ? "ErrorLog_" : "Log_";

        await WriteLock.WaitAsync(cancellationToken);
        try
        {
            var logDirectory = ResolveLogDirectory();
            Directory.CreateDirectory(logDirectory);

            var fileTimestamp = timestamp;
            string path;
            do
            {
                path = Path.Combine(
                    logDirectory,
                    $"{filePrefix}{fileTimestamp:yyyyMMddHHmmssffff}.txt");
                fileTimestamp = fileTimestamp.AddTicks(1);
            }
            while (File.Exists(path));

            await File.WriteAllTextAsync(path, record, new UTF8Encoding(false), cancellationToken);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not write an MCP activity log file.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Permission denied while writing an MCP activity log file.");
        }
        finally
        {
            WriteLock.Release();
        }
    }

    public static string SerializeForLog<T>(T value)
    {
        try
        {
            return JsonSerializer.Serialize(value, JsonOptions);
        }
        catch (JsonException)
        {
            return "[Content could not be serialized for logging.]";
        }
        catch (NotSupportedException)
        {
            return "[Content could not be serialized for logging.]";
        }
    }

    public static string? RedactUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return value;
        }

        var builder = new UriBuilder(uri)
        {
            UserName = string.Empty,
            Password = string.Empty
        };
        var query = builder.Query.TrimStart('?');
        if (query.Length > 0)
        {
            builder.Query = string.Join("&", query.Split('&').Select(part =>
            {
                var separator = part.IndexOf('=');
                var key = separator < 0 ? part : part[..separator];
                return SensitiveName.IsMatch(Uri.UnescapeDataString(key.Replace("+", " ", StringComparison.Ordinal)))
                    ? $"{key}=[REDACTED]"
                    : part;
            }));
        }

        return builder.Uri.ToString();
    }

    private static string ResolveLogDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "JiraGitHubMcp.csproj")))
            {
                return Path.Combine(directory.Parent!.FullName, "Logs");
            }

            directory = directory.Parent;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "src", "Logs");
    }

    private static string RedactContent(string? content)
    {
        if (content is null)
        {
            return "[none]";
        }

        var redacted = RedactJson(content);
        foreach (var variableName in new[] { "GITHUB_TOKEN", "JIRA_API_TOKEN", "CONFLUENCE_API_TOKEN" })
        {
            var secret = Environment.GetEnvironmentVariable(variableName);
            if (!string.IsNullOrEmpty(secret))
            {
                redacted = redacted.Replace(secret, "[REDACTED]", StringComparison.Ordinal);
            }
        }

        return redacted;
    }

    private static string RedactJson(string content)
    {
        try
        {
            var value = JsonNode.Parse(content);
            RedactJsonNode(value);
            return value?.ToJsonString(JsonOptions) ?? "null";
        }
        catch (JsonException)
        {
            return content;
        }
    }

    private static void RedactJsonNode(JsonNode? node)
    {
        if (node is JsonObject objectNode)
        {
            foreach (var property in objectNode.ToArray())
            {
                if (SensitiveName.IsMatch(property.Key))
                {
                    objectNode[property.Key] = "[REDACTED]";
                }
                else
                {
                    RedactJsonNode(property.Value);
                }
            }
        }
        else if (node is JsonArray arrayNode)
        {
            foreach (var item in arrayNode)
            {
                RedactJsonNode(item);
            }
        }
    }
}
