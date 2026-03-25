namespace AICodeReview.Models;

public class SonarIssueSearchResponse
{
    public List<SonarRawIssue> Issues { get; set; } = new();
}

public class SonarRawIssue
{
    public string Key { get; set; } = string.Empty;
    public string Rule { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Component { get; set; } = string.Empty;
    public int Line { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}

// Lightweight summary passed into the review pipeline
public class SonarIssueSummary
{
    public string Rule { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty; // already mapped to Critical/High/Medium/Low
    public int Line { get; set; }
}
