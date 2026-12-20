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
    private static readonly TimeSpan RetentionCheckInterval = TimeSpan.FromHours(24);
    private static readonly TimeSpan LogRetention = TimeSpan.FromDays(30);
    private const int MaximumLogFiles = 5000;
    private static DateTime _lastRetentionCheckUtc = DateTime.MinValue;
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
            .AppendLine($"==== ==== ===== ==== ==== ==== ===== ==== ==== ==== ===== ====")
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
            .AppendLine(Environment.NewLine)
            .ToString();

        var isError = !string.Equals(outcome, "success", StringComparison.Ordinal);
        var filePrefix = isError ? "ErrorLog_" : "Log_";

        await WriteLock.WaitAsync(cancellationToken);
        try
        {
            var logDirectory = ResolveLogDirectory();
            Directory.CreateDirectory(logDirectory);
            PruneLogsIfDue(logDirectory, timestamp.UtcDateTime);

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

    internal static int PruneLogFiles(
        string logDirectory,
        DateTime utcNow,
        TimeSpan retention,
        int maximumFiles)
    {
        var files = EnumerateLogFiles(logDirectory).ToArray();
        var deletedCount = 0;

        foreach (var file in files.Where(file => utcNow - file.LastWriteTimeUtc > retention))
        {
            file.Delete();
            deletedCount++;
        }

        var remainingFiles = EnumerateLogFiles(logDirectory)
            .OrderBy(file => file.LastWriteTimeUtc)
            .ThenBy(file => file.Name, StringComparer.Ordinal)
            .ToArray();
        var excessCount = Math.Max(0, remainingFiles.Length - maximumFiles);
        foreach (var file in remainingFiles.Take(excessCount))
        {
            file.Delete();
            deletedCount++;
        }

        return deletedCount;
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

    private void PruneLogsIfDue(string logDirectory, DateTime utcNow)
    {
        if (utcNow - _lastRetentionCheckUtc < RetentionCheckInterval)
        {
            return;
        }

        try
        {
            PruneLogFiles(logDirectory, utcNow, LogRetention, MaximumLogFiles);
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Could not prune expired MCP activity log files.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "Permission denied while pruning MCP activity log files.");
        }

        _lastRetentionCheckUtc = utcNow;
    }

    private static IEnumerable<FileInfo> EnumerateLogFiles(string logDirectory) =>
        Directory.EnumerateFiles(logDirectory, "*.txt", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .Where(file =>
                file.Name.StartsWith("Log_", StringComparison.Ordinal) ||
                file.Name.StartsWith("ErrorLog_", StringComparison.Ordinal));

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
