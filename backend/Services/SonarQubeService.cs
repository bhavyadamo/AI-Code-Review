using System.Net.Http.Headers;
using System.Text.Json;
using AICodeReview.Models;
using AICodeReview.Services.Interfaces;

namespace AICodeReview.Services;

public class SonarQubeService : ISonarQubeService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SonarQubeService> _logger;
    private readonly string _baseUrl;
    private readonly string _token;
    private readonly string _projectKey;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool IsConfigured { get; }

    public SonarQubeService(HttpClient httpClient, IConfiguration config, ILogger<SonarQubeService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = config["SonarQube:BaseUrl"] ?? string.Empty;
        _token = config["SonarQube:Token"] ?? string.Empty;
        _projectKey = config["SonarQube:ProjectKey"] ?? string.Empty;

        IsConfigured = !string.IsNullOrWhiteSpace(_baseUrl) && !string.IsNullOrWhiteSpace(_projectKey);

        if (IsConfigured && !string.IsNullOrWhiteSpace(_token))
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _token);
    }

    public async Task<List<SonarIssueSummary>> GetIssuesForFileAsync(string filePath, string branch)
    {
        if (!IsConfigured)
            return new List<SonarIssueSummary>();

        try
        {
            var normalizedPath = NormalizeFilePath(filePath);
            var componentKey = $"{_projectKey}:{normalizedPath}";
            var url = $"{_baseUrl}/api/issues/search"
                + $"?componentKeys={Uri.EscapeDataString(componentKey)}"
                + $"&branch={Uri.EscapeDataString(branch)}"
                + "&statuses=OPEN,CONFIRMED"
                + "&ps=50";

            _logger.LogInformation("Fetching SonarQube issues for: {Component}", componentKey);

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("SonarQube API returned {Status} for {Component}", response.StatusCode, componentKey);
                return new List<SonarIssueSummary>();
            }

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<SonarIssueSearchResponse>(json, JsonOptions);
            if (result?.Issues == null)
                return new List<SonarIssueSummary>();

            return result.Issues
                .Select(i => new SonarIssueSummary
                {
                    Rule = i.Rule,
                    Message = i.Message,
                    Type = i.Type,
                    Severity = MapSeverity(i.Severity),
                    Line = i.Line > 0 ? i.Line : 1
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SonarQube fetch failed for {FilePath} — falling back to AI-only review", filePath);
            return new List<SonarIssueSummary>();
        }
    }

    private static string MapSeverity(string sonarSeverity) => sonarSeverity?.ToUpperInvariant() switch
    {
        "BLOCKER"  => "Critical",
        "CRITICAL" => "Critical",
        "MAJOR"    => "High",
        "MINOR"    => "Medium",
        "INFO"     => "Low",
        _          => "Medium"
    };

    // Strips Azure DevOps-style path prefix: $/Project/Repo/src/... -> src/...
    private static string NormalizeFilePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return path;

        // Remove leading $/ or /
        var normalized = path.TrimStart('$', '/');

        // If path looks like "Project/Repo/rest" strip first two segments
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 2 && !parts[0].Contains('.'))
            normalized = string.Join("/", parts.Skip(2));

        return normalized;
    }
}
