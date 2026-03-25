namespace AICodeReview.Models;

public class FixSuggestionDto
{
    public string OriginalCode { get; set; } = string.Empty;
    public string FixedCode { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}

public class FixSuggestionRequest
{
    public string FilePath { get; set; } = string.Empty;
    public string CodeSnippet { get; set; } = string.Empty;
    public string IssueDescription { get; set; } = string.Empty;
}

public class ApplyFixesRequest
{
    public int PrId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public List<FileFixItem> Fixes { get; set; } = new();
}

public class FileFixItem
{
    public string FilePath { get; set; } = string.Empty;
    public string OriginalContent { get; set; } = string.Empty;
    public string FixedContent { get; set; } = string.Empty;
}

public class ApplyFixesResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CommitId { get; set; }
}
