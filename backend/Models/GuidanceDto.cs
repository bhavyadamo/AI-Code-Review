namespace AICodeReview.Models;

public class GuidanceRequest
{
    public string FileName { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string IssueDescription { get; set; } = string.Empty;
    public string SuggestedFix { get; set; } = string.Empty;
    public string? OriginalCode { get; set; }
}

public class GuidanceDto
{
    public string Overview { get; set; } = string.Empty;
    public List<string> Steps { get; set; } = new();
    public string BestPractice { get; set; } = string.Empty;
}
