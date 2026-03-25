namespace AICodeReview.Models;

public class RiskAssessmentDto
{
    public int PrId { get; set; }
    public int RiskScore { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
    public string MergeRecommendation { get; set; } = string.Empty;
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public string Reasoning { get; set; } = string.Empty;
}

public class AzureDevOpsIterationsResponse
{
    public List<AzureDevOpsIteration> Value { get; set; } = new();
    public int Count { get; set; }
}

public class AzureDevOpsIteration
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}

public class AzureDevOpsChangesResponse
{
    public List<AzureDevOpsChange> ChangeEntries { get; set; } = new();
}

public class AzureDevOpsChange
{
    public AzureDevOpsChangeItem Item { get; set; } = new();
    public string ChangeType { get; set; } = string.Empty;
}

public class AzureDevOpsChangeItem
{
    public string Path { get; set; } = string.Empty;
    public string ObjectId { get; set; } = string.Empty;
    public string GitObjectType { get; set; } = string.Empty;
}

public class AzureDevOpsPushResponse
{
    public int PushId { get; set; }
    public AzureDevOpsCommitRef Commits { get; set; } = new();
}

public class AzureDevOpsCommitRef
{
    public string CommitId { get; set; } = string.Empty;
}

public class AzureDevOpsPushRequest
{
    public List<AzureDevOpsRefUpdate> RefUpdates { get; set; } = new();
    public List<AzureDevOpsPushCommit> Commits { get; set; } = new();
}

public class AzureDevOpsRefUpdate
{
    public string Name { get; set; } = string.Empty;
    public string OldObjectId { get; set; } = string.Empty;
}

public class AzureDevOpsPushCommit
{
    public string Comment { get; set; } = string.Empty;
    public List<AzureDevOpsFileChange> Changes { get; set; } = new();
}

public class AzureDevOpsFileChange
{
    public string ChangeType { get; set; } = string.Empty;
    public AzureDevOpsFileItem Item { get; set; } = new();
    public AzureDevOpsNewContent NewContent { get; set; } = new();
}

public class AzureDevOpsFileItem
{
    public string Path { get; set; } = string.Empty;
}

public class AzureDevOpsNewContent
{
    public string Content { get; set; } = string.Empty;
    public string ContentType { get; set; } = "rawtext";
}

public class AzureDevOpsBranchResponse
{
    public string Name { get; set; } = string.Empty;
    public AzureDevOpsCommitHead Commit { get; set; } = new();
}

public class AzureDevOpsCommitHead
{
    public string CommitId { get; set; } = string.Empty;
}
