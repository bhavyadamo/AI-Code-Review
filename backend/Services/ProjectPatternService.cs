using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AICodeReview.Services;

public class ProjectPatternService
{
    private readonly ProjectPatternsConfig _config;
    private readonly ILogger<ProjectPatternService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ProjectPatternService(ILogger<ProjectPatternService> logger)
    {
        _logger = logger;
        var jsonPath = Path.Combine(AppContext.BaseDirectory, "project-patterns.json");
        try
        {
            var json = File.ReadAllText(jsonPath);
            _config = JsonSerializer.Deserialize<ProjectPatternsConfig>(json, JsonOptions)
                ?? new ProjectPatternsConfig();
            _logger.LogInformation("Loaded project patterns: {Count} layer definitions", _config.Projects.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load project-patterns.json from {Path}. Pattern checks disabled.", jsonPath);
            _config = new ProjectPatternsConfig();
        }
    }

    public string GetContextForFile(string filePath)
    {
        // Find the most specific matching project/layer entry
        var matched = _config.Projects.Values
            .Where(p => p.PathPatterns.Any(pattern =>
                filePath.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(p => p.PathPatterns.Max(pat => pat.Length))
            .FirstOrDefault();

        var sb = new StringBuilder();
        sb.AppendLine("--- PROJECT CONVENTIONS (check this file against these rules) ---");

        if (_config.UniversalRules.Count > 0)
        {
            sb.AppendLine("Universal rules (apply to ALL files in this codebase):");
            foreach (var rule in _config.UniversalRules)
                sb.AppendLine($"- {rule}");
        }

        if (matched != null)
        {
            sb.AppendLine($"\nDetected layer: {matched.Description}");

            if (matched.NamingConventions.Count > 0)
            {
                sb.AppendLine("\nNaming conventions for this layer:");
                foreach (var c in matched.NamingConventions)
                    sb.AppendLine($"- {c}");
            }

            if (matched.LayerRules.Count > 0)
            {
                sb.AppendLine("\nArchitectural rules for this layer:");
                foreach (var r in matched.LayerRules)
                    sb.AppendLine($"- {r}");
            }

            if (matched.ChecklistItems.Count > 0)
            {
                sb.AppendLine("\nReview checklist — flag a violation for each item that is NOT satisfied:");
                foreach (var item in matched.ChecklistItems)
                    sb.AppendLine($"- [ ] {item}");
            }
        }
        else
        {
            sb.AppendLine("\nNo specific layer pattern matched for this file path. Apply universal rules and anti-patterns only.");
        }

        if (_config.AntiPatterns.Count > 0)
        {
            sb.AppendLine("\nCommon anti-patterns to flag if present:");
            foreach (var ap in _config.AntiPatterns)
                sb.AppendLine($"- {ap}");
        }

        sb.AppendLine("\n--- END PROJECT CONVENTIONS ---");
        sb.AppendLine("For convention or pattern violations, set severity to 'Low' unless the violation directly causes a security or correctness bug.");

        return sb.ToString();
    }
}

public class ProjectPatternsConfig
{
    [JsonPropertyName("universalRules")]
    public List<string> UniversalRules { get; set; } = new();

    [JsonPropertyName("antiPatterns")]
    public List<string> AntiPatterns { get; set; } = new();

    [JsonPropertyName("projects")]
    public Dictionary<string, ProjectPatternEntry> Projects { get; set; } = new();
}

public class ProjectPatternEntry
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("pathPatterns")]
    public List<string> PathPatterns { get; set; } = new();

    [JsonPropertyName("namingConventions")]
    public List<string> NamingConventions { get; set; } = new();

    [JsonPropertyName("layerRules")]
    public List<string> LayerRules { get; set; } = new();

    [JsonPropertyName("checklistItems")]
    public List<string> ChecklistItems { get; set; } = new();
}
