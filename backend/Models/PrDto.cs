namespace AICodeReview.Models;

public class PrDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string SourceBranch { get; set; } = string.Empty;
    public string TargetBranch { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? RiskScore { get; set; }
    public string? RiskLevel { get; set; }
    public string? MergeRecommendation { get; set; }
    public bool ReviewRun { get; set; }
}

public class PrListResponse
{
    public List<PrDto> Value { get; set; } = new();
    public int Count { get; set; }
}

public class AzureDevOpsPrResponse
{
    public List<AzureDevOpsPr> Value { get; set; } = new();
    public int Count { get; set; }
}

public class AzureDevOpsPr
{
    public int PullRequestId { get; set; }
    public string Title { get; set; } = string.Empty;
    public AzureDevOpsIdentity CreatedBy { get; set; } = new();
    public string SourceRefName { get; set; } = string.Empty;
    public string TargetRefName { get; set; } = string.Empty;
    public DateTime CreationDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class AzureDevOpsIdentity
{
    public string DisplayName { get; set; } = string.Empty;
    public string UniqueName { get; set; } = string.Empty;
}
