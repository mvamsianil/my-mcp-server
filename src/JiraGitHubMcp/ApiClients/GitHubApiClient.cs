using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol;

namespace JiraGitHubMcp.ApiClients;

public sealed class GitHubApiClient
{
    private const string ApiVersion = "2026-03-10";
    private readonly HttpClient _httpClient;

    public GitHubApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("https://api.github.com/");
    }

    public async Task<JsonDocument> GetAsync(string path, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Get, path, null, cancellationToken);

    public async Task<JsonDocument> PostAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Post, path, body, cancellationToken);

    public async Task<JsonDocument> PutAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Put, path, body, cancellationToken);

    public async Task<JsonDocument> PatchAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Patch, path, body, cancellationToken);

    public async Task<JsonDocument> DeleteAsync(string path, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Delete, path, null, cancellationToken);

    public static string RepositoryPath(string owner, string repository)
    {
        ValidatePathSegment(owner, nameof(owner));
        ValidatePathSegment(repository, nameof(repository));
        return $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}";
    }

    private async Task<JsonDocument> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new McpException("Set the GITHUB_TOKEN environment variable to use GitHub tools.");
        }

        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", ApiVersion);
        request.Headers.UserAgent.ParseAdd("JiraGitHubWorkflowMcp/1.0");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new McpException(
                $"GitHub API returned HTTP {(int)response.StatusCode} ({response.StatusCode}): {Limit(responseBody)}");
        }

        return string.IsNullOrWhiteSpace(responseBody)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(responseBody);
    }

    private static void ValidatePathSegment(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value is "." or ".." ||
            !Regex.IsMatch(value, @"^[A-Za-z0-9_.-]+$"))
        {
            throw new McpException($"{parameterName} must contain only letters, numbers, '.', '_' or '-'.");
        }
    }

    internal static string Limit(string value) => value.Length <= 2000 ? value : value[..2000] + "...";
}
