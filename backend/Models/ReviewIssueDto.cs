namespace AICodeReview.Models;

public class ReviewIssueDto
{
    public string FileName { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RootCause { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
    public string SuggestedFix { get; set; } = string.Empty;
    public string OriginalCode { get; set; } = string.Empty;
    public string FixedCode { get; set; } = string.Empty;
    public string PreventionGuideline { get; set; } = string.Empty;

    // "AI", "SonarQube", or "Both"
    public string Source { get; set; } = "AI";

    // SonarQube rule key e.g. "squid:S1234" (null for AI-only issues)
    public string? RuleKey { get; set; }
}

public class ReviewResultDto
{
    public string Summary { get; set; } = string.Empty;
    public int RiskScore { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
    public string MergeRecommendation { get; set; } = string.Empty;
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public List<ReviewIssueDto> Issues { get; set; } = new();
    public RcaDetailsDto? Rca { get; set; }
    public int SonarQubeCount { get; set; }
    public int AiCount { get; set; }
}

public class AIReviewResponse
{
    public string Summary { get; set; } = string.Empty;
    public int RiskScore { get; set; }
    public List<ReviewIssueDto> Issues { get; set; } = new();
}
