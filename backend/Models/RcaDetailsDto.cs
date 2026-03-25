namespace AICodeReview.Models;

public class RcaDetailsDto
{
    public int TotalIssues { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public int RiskScore { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
    public string AiSummary { get; set; } = string.Empty;
    public List<string> PrimaryCauses { get; set; } = new();
    public string MergeRecommendation { get; set; } = string.Empty;
}
