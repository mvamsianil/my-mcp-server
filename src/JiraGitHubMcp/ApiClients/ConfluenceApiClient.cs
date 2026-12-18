using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;

namespace JiraGitHubMcp.ApiClients;

public sealed class ConfluenceApiClient
{
    private readonly HttpClient _httpClient;

    public ConfluenceApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<JsonDocument> GetAsync(string path, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Get, path, null, cancellationToken);

    public async Task<JsonDocument> PostAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Post, path, body, cancellationToken);

    public async Task<JsonDocument> PutAsync(string path, object body, CancellationToken cancellationToken) =>
        await SendAsync(HttpMethod.Put, path, body, cancellationToken);

    private async Task<JsonDocument> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        var baseUrl = Environment.GetEnvironmentVariable("CONFLUENCE_BASE_URL");
        var email = Environment.GetEnvironmentVariable("CONFLUENCE_EMAIL");
        var token = Environment.GetEnvironmentVariable("CONFLUENCE_API_TOKEN");

        if (string.IsNullOrWhiteSpace(baseUrl) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            throw new McpException(
                "Set CONFLUENCE_BASE_URL, CONFLUENCE_EMAIL, and CONFLUENCE_API_TOKEN to use Confluence tools.");
        }

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment))
        {
            throw new McpException("CONFLUENCE_BASE_URL must be an HTTPS Confluence site URL.");
        }

        var requestUri = new Uri(baseUri.ToString().TrimEnd('/') + "/" + path.TrimStart('/'), UriKind.Absolute);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{email}:{token}"));
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new McpException(
                $"Confluence API returned HTTP {(int)response.StatusCode} ({response.StatusCode}): {Limit(responseBody)}");
        }

        return string.IsNullOrWhiteSpace(responseBody)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(responseBody);
    }

    private static string Limit(string value) =>
        value.Length <= 2000 ? value : value[..2000] + "...";

    public static string CreateStorageBody(string text)
    {
        var escaped = new JsonObject
        {
            ["type"] = "page",
            ["title"] = "",
            ["space"] = new JsonObject(),
            ["body"] = new JsonObject
            {
                ["storage"] = new JsonObject
                {
                    ["value"] = text,
                    ["representation"] = "storage"
                }
            }
        };
        return escaped.ToJsonString();
    }
}
